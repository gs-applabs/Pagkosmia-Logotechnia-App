import {readFileSync,writeFileSync,mkdirSync,existsSync} from "node:fs";
import {resolve,dirname} from "node:path";
import {fileURLToPath} from "node:url";
import {execFileSync} from "node:child_process";
import {createHash} from "node:crypto";
import {adaptive,validateReviewRows} from "./editorial-adaptive-core.mjs";
const root=resolve(dirname(fileURLToPath(import.meta.url)),"..");
const read=p=>JSON.parse(readFileSync(resolve(root,p),"utf8"));
const sha=s=>createHash("sha256").update(s,"utf8").digest("hex");
const git=(...args)=>execFileSync("git",args,{cwd:root,encoding:"utf8",maxBuffer:32*1024*1024}).trim();
const planPath="data/editorial-certification/E003-program.json";
const pinsPath="data/editorial-certification/E003-review-pins.json";
const statusPath="data/editorial-certification/E003-adaptive-status.json";
const program=read(planPath), pinRecord=read(pinsPath);
const tree=git("ls-tree","-r","HEAD").split("\n");
const paths=new Map(tree.map(s=>{const [meta,path]=s.split("\t");return [path,meta.split(" ").at(-1)]}));
const recoveryPaths=new Map();
for(const [p,b] of paths){
  if(!/^data\/(?:translation-recovery|editorial-certification\/archived-patches)\/R\d+\.json$/.test(p))continue;
  const rev=p.split("/").at(-1).slice(0,-5);
  if(recoveryPaths.has(rev))throw Error("Duplicate active/archived revision: "+rev);
  recoveryPaths.set(rev,p);
}
const blobs=Object.fromEntries([...recoveryPaths].map(([rev,p])=>[rev,paths.get(p)]));
const pin=pinRecord.patches;
const args=process.argv.slice(2);
const save=(path,obj)=>writeFileSync(resolve(root,path),JSON.stringify(obj,null,2)+"\n","utf8");
const readCommitted=p=>{
  const raw=readFileSync(resolve(root,p));
  const blob=createHash("sha1").update("blob "+raw.length+"\0").update(raw).digest("hex");
  if(blob!==paths.get(p))throw Error("Worktree differs from committed file: "+p);
  return JSON.parse(raw.toString("utf8"));
};
const known=new Set([...program.recentEvidenceBaseline.patches,...program.sessionEvidence.map(e=>e.patch)]);
// Binding is explicitly authorized only after real editorial work was committed.
// Existing changed pins are never silently renewed.
const bind=args.indexOf("--bind");
if(bind>=0){
  const rev=args[bind+1],e=program.sessionEvidence.find(x=>x.patch===rev);
  if(!e||!blobs[rev]||pin[rev])throw Error("Bind only new reviewed revision; existing pins require explicit re-review evidence.");
  const q=readCommitted(recoveryPaths.get(rev));
  if(q.changes.length!==e.reviewedRows||q.work!==e.work||q.changes[0].id!==e.firstId||q.changes.at(-1).id!==e.lastId)throw Error("Review scope mismatch");
  pin[rev]=blobs[rev];
}
const patches=Object.keys(blobs).sort((a,b)=>Number(b.slice(1))-Number(a.slice(1))).map(rev=>readCommitted(recoveryPaths.get(rev)));
const reviewedKeys=validateReviewRows(program,pin,blobs,patches);
if(bind>=0)save(pinsPath,pinRecord);
const baselineValid=program.recentEvidenceBaseline.patches.every(rev=>pin[rev]===blobs[rev]&&typeof pin[rev]==="string");
const baselineSet=new Set(program.recentEvidenceBaseline.patches);
const pending=patches.filter(q=>!known.has(q.revision)||pin[q.revision]!==blobs[q.revision]||(!baselineValid&&baselineSet.has(q.revision)));
const workCounts=new Map();for(const q of pending)workCounts.set(q.work,(workCounts.get(q.work)||0)+q.changes.length);
const preferred=program.latestSession.work;
pending.sort((a,b)=>(a.work===preferred?0:1)-(b.work===preferred?0:1)||workCounts.get(a.work)-workCounts.get(b.work)||a.work.localeCompare(b.work)||Number(b.revision.slice(1))-Number(a.revision.slice(1)));
const state=adaptive(program,pin,blobs,pending.map(q=>({patch:q.revision,rows:q.changes.length,work:q.work})));
if(args.includes("--write"))save(statusPath,state);
const batchArg=args.indexOf("--batch");
if(batchArg>=0){
  const target=resolve(args[batchArg+1]);if(existsSync(target))throw Error("Refusing to overwrite batch");
  const sourceIndex=readCommitted("data/source-backlog/index.json");
  const sourceCache=new Map(),ids=new Set(),rows=[];
  for(const entry of state.nextBatch.patches){
    const q=patches.find(x=>x.revision===entry.patch);
    if(!sourceCache.has(q.work)){
      const map=new Map();
      for(const f of sourceIndex.works[q.work]?.packets||[]){
        const path="data/source-backlog/"+f.path;
        const raw=readFileSync(resolve(root,path));
        if(createHash("sha256").update(raw).digest("hex")!==f.sha256)throw Error("Source packet hash mismatch: "+path);
        for(const row of JSON.parse(raw.toString("utf8")).blocks){
          if(map.has(row.id))throw Error("Duplicate source ID");
          map.set(row.id,{source:row.source,packet:path});
        }
      }
      sourceCache.set(q.work,map);
    }
    const map=sourceCache.get(q.work);
    for(const c of q.changes){
      const witness=map.get(c.id),key=q.work+"\0"+c.id;
      if(reviewedKeys.has(key)||ids.has(key)||!witness||sha(witness.source)!==c.source_sha256||!c.el.trim())throw Error("Invalid bilingual row: "+key);
      ids.add(key);rows.push({patch:q.revision,patchPath:recoveryPaths.get(q.revision),archived:recoveryPaths.get(q.revision).includes("/archived-patches/"),work:q.work,id:c.id,source:witness.source,sourcePacket:witness.packet,sourceSha256:c.source_sha256,greek:c.el,greekSha256:sha(c.el)});
    }
  }
  mkdirSync(dirname(target),{recursive:true});writeFileSync(target,JSON.stringify({status:"prepared-for-review-not-reviewed",rows},null,2)+"\n","utf8");
}
console.log(JSON.stringify(state,null,2));
