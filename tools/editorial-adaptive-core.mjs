export function adaptive(program,pins,blobs,candidates=[]){
  const validInt=n=>Number.isSafeInteger(n)&&n>=0;
  const evidence=program.sessionEvidence||[], baseline=program.recentEvidenceBaseline;
  const revisions=[...baseline.patches,...evidence.map(e=>e.patch)];
  if(new Set(revisions).size!==revisions.length)throw Error("Duplicate review patch");
  const valid=rev=>typeof pins[rev]==="string"&&pins[rev]===blobs[rev];
  const baselineValid=baseline.patches.every(valid);
  const perSession=new Map(),stale=[];
  let reviewed=baselineValid?baseline.reviewedRows:0,corrected=baselineValid?baseline.correctedRows:0;
  if(!baselineValid)stale.push(...baseline.patches);
  for(const e of evidence){
    if(!validInt(e.reviewedRows)||!validInt(e.correctedRows)||e.correctedRows>e.reviewedRows||!validInt(e.session)||e.session===0||!Array.isArray(e.correctedIds)||new Set(e.correctedIds).size!==e.correctedRows)throw Error("Invalid evidence "+e.patch);
    if(!valid(e.patch)){stale.push(e.patch);continue}
    reviewed+=e.reviewedRows;corrected+=e.correctedRows;
    perSession.set(e.session,(perSession.get(e.session)||0)+e.reviewedRows);
  }
  const elapsed=Math.max(0,...program.sessions.filter(s=>s.status!=="not-started").map(s=>s.session),...evidence.map(e=>e.session));
  const recent=Array.from({length:Math.min(5,elapsed)},(_,i)=>perSession.get(elapsed-Math.min(5,elapsed)+1+i)||0).sort((a,b)=>a-b);
  const mid=Math.floor(recent.length/2), median=recent.length?(recent.length%2?recent[mid]:(recent[mid-1]+recent[mid])/2):0;
  const scope=program.sourceTarget.trackedOriginalBlocks;
  if(!validInt(scope)||reviewed>scope)throw Error("Invalid tracked scope");
  const remaining=scope-reviewed, last=perSession.get(elapsed)||0;
  const nextTarget=Math.min(remaining,Math.max(500,Math.ceil(Math.max(2*median,1.15*last)/50)*50));
  const known=new Set([...(baselineValid?baseline.patches:[]),...evidence.filter(e=>valid(e.patch)).map(e=>e.patch)]);
  let batchRows=0;const next=[];
  const selected=new Set();
  for(const c of candidates){
    if(!validInt(c.rows)||c.rows===0||selected.has(c.patch))throw Error("Invalid candidate "+c.patch);
    selected.add(c.patch);
    if(known.has(c.patch)||batchRows>=nextTarget)continue;
    if(next.length&&c.work!==next[0].work)break;
    next.push(c);batchRows+=c.rows;
  }
  return {mode:"adaptive",originalSessionGoal:20,elapsedSessions:elapsed,recordedReviewRowsBoundToSnapshot:reviewed,recordedCorrections:corrected,scopeRowsProvisional:scope,remainingProvisional:remaining,rollingMedianRows:median,lastActualRows:last,nextStretchTargetRows:nextTarget,estimatedRemainingSessionsAtObservedRate:median>0?Math.ceil(remaining/median):null,estimatedTotalSessionsAtObservedRate:median>0?elapsed+Math.ceil(remaining/median):null,illustrativeRemainingAtStretchRate:nextTarget>0?Math.ceil(remaining/nextTarget):0,stalePatches:stale,nextBatch:{rows:batchRows,patches:next},fullCertification:false,qualification:"Snapshot-bound recorded editorial evidence only, not canonical replay or independent certification. Estimates exclude unresolved edition and Greek-only coverage; recompute after each completed session. Stretch target is not measured throughput."};
}
