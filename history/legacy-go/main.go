package main

import (
	"archive/zip"
	"bytes"
	"context"
	_ "embed"
	"errors"
	"fmt"
	"io"
	"io/fs"
	"mime"
	"net"
	"net/http"
	"os"
	"path"
	"strings"
	"time"
)

//go:generate python3 pack_site.py
//go:embed content.zip
var resources []byte

const preferredAddress = "127.0.0.1:41822"
const alternateAddress = "127.0.0.1:41823"
const identity = "pagkosmia-logotechnia-0.8.0-working"

// ServeFileFS requires seekable files for byte ranges and file downloads.
// Read only the requested ZIP member while retaining its file metadata.
type packedSite struct {
	archive *zip.Reader
}

func (site packedSite) Stat(name string) (fs.FileInfo, error) {
	return fs.Stat(site.archive, name)
}

func (site packedSite) Open(name string) (fs.File, error) {
	member, err := site.archive.Open(name)
	if err != nil {
		return nil, err
	}
	info, err := member.Stat()
	if err != nil {
		member.Close()
		return nil, err
	}
	if info.IsDir() {
		return member, nil
	}
	defer member.Close()
	body, err := io.ReadAll(member)
	if err != nil {
		return nil, err
	}
	return &siteFile{Reader: bytes.NewReader(body), info: info}, nil
}

type siteFile struct {
	*bytes.Reader
	info fs.FileInfo
}

func (file *siteFile) Stat() (fs.FileInfo, error) { return file.info, nil }

func (file *siteFile) Close() error { return nil }

func main() {
	if err := run(); err != nil {
		showError("Δεν άνοιξε η Παγκόσμια Λογοτεχνία. " + err.Error())
		os.Exit(1)
	}
}

func sameApp(url string) bool {
	client := http.Client{Timeout: 900 * time.Millisecond}
	response, err := client.Get(url + "/_identity")
	if err != nil {
		return false
	}
	defer response.Body.Close()
	body, err := io.ReadAll(io.LimitReader(response.Body, 128))
	return err == nil && response.StatusCode == http.StatusOK && string(body) == identity
}

func run() error {
	host := preferredAddress
	test := os.Getenv("HOLMES_HEADLESS_TEST") == "1"
	if test {
		host = "127.0.0.1:0"
	}
	archive, err := zip.NewReader(bytes.NewReader(resources), int64(len(resources)))
	if err != nil {
		return err
	}
	listener, err := net.Listen("tcp4", host)
	if err != nil && !test {
		url := "http://" + host
		if sameApp(url) {
			return openWindow(url + "/")
		}
		host = alternateAddress
		listener, err = net.Listen("tcp4", host)
		if err != nil && sameApp("http://"+host) {
			return openWindow("http://" + host + "/")
		}
	}
	if err != nil {
		return fmt.Errorf("Η εφαρμογή δεν μπόρεσε να ανοίξει την τοπική θύρα (%s): %w", host, err)
	}
	defer listener.Close()
	host = listener.Addr().String()
	origin := "http://" + host
	quit := make(chan struct{}, 1)
	server := &http.Server{
		Handler:           handler(packedSite{archive: archive}, host, origin, quit),
		ReadHeaderTimeout: 4 * time.Second,
		IdleTimeout:       45 * time.Second,
	}
	result := make(chan error, 1)
	go func() { result <- server.Serve(listener) }()
	if test {
		fmt.Println(origin + "/")
	} else if err := openWindow(origin + "/"); err != nil {
		server.Close()
		return err
	}
	select {
	case err := <-result:
		if !errors.Is(err, http.ErrServerClosed) {
			return err
		}
	case <-quit:
		ctx, cancel := context.WithTimeout(context.Background(), 2*time.Second)
		defer cancel()
		return server.Shutdown(ctx)
	}
	return nil
}

func handler(shelf fs.FS, host, origin string, quit chan struct{}) http.Handler {
	mime.AddExtensionType(".epub", "application/epub+zip")
	mime.AddExtensionType(".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document")
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		if r.Host != host {
			http.Error(w, "Unknown host", http.StatusForbidden)
			return
		}
		w.Header().Set("X-Content-Type-Options", "nosniff")
		w.Header().Set("Cache-Control", "no-cache")
		w.Header().Set("Content-Security-Policy", "default-src 'self'; frame-ancestors 'none'; object-src 'none'; base-uri 'none'")
		w.Header().Set("Referrer-Policy", "no-referrer")
		if r.URL.Path == "/_exit" && r.Method == http.MethodPost {
			if r.Header.Get("Origin") != origin || r.Header.Get("X-Holmes-Action") != "exit" {
				http.Error(w, "Forbidden", http.StatusForbidden)
				return
			}
			w.WriteHeader(http.StatusNoContent)
			select {
			case quit <- struct{}{}:
			default:
			}
			return
		}
		if r.Method != http.MethodGet && r.Method != http.MethodHead {
			http.Error(w, "Method not allowed", http.StatusMethodNotAllowed)
			return
		}
		name := strings.TrimPrefix(r.URL.Path, "/")
		if name == "_identity" {
			fmt.Fprint(w, identity)
			return
		}
		if name == "" {
			name = "index.html"
		}
		info, err := fs.Stat(shelf, name)
		if err != nil || info.IsDir() {
			http.NotFound(w, r)
			return
		}
		if strings.HasPrefix(name, "books/") {
			w.Header().Set("Content-Disposition", fmt.Sprintf("attachment; filename=%q", path.Base(name)))
		}
		http.ServeFileFS(w, r, shelf, name)
	})
}
