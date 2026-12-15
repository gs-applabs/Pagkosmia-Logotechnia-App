import test from "node:test";
import assert from "node:assert/strict";
import {adaptive} from "../tools/editorial-adaptive-core.mjs";
const fixture={sourceTarget:{trackedOriginalBlocks:1000},recentEvidenceBaseline:{patches:["R1"],reviewedRows:50,correctedRows:5},sessions:[{session:1,status:"partial"}],sessionEvidence:[{session:1,patch:"R2",reviewedRows:200,correctedRows:1,correctedIds:["x"]}]};
const pins={R1:"a",R2:"b"};
test("adaptive forecast and actual credit",()=>{const p=adaptive(fixture,pins,pins);assert.equal(p.recordedReviewRowsBoundToSnapshot,250);assert.equal(p.estimatedRemainingSessionsAtObservedRate,4);assert.equal(p.nextStretchTargetRows,500)});
test("stale pin",()=>{const p=adaptive(fixture,pins,{...pins,R2:"c"});assert.equal(p.recordedReviewRowsBoundToSnapshot,50);assert.deepEqual(p.stalePatches,["R2"]);assert.equal(p.estimatedTotalSessionsAtObservedRate,null)});
test("skip reviewed and pack whole batches",()=>{const p=adaptive(fixture,pins,pins,[{patch:"R2",work:"x",rows:200},{patch:"R3",work:"x",rows:300},{patch:"R4",work:"x",rows:250}]);assert.equal(p.nextBatch.rows,550)});
test("reject duplicate claims",()=>assert.throws(()=>adaptive({...fixture,sessionEvidence:[...fixture.sessionEvidence,...fixture.sessionEvidence]},pins,pins)));
test("do not mix works",()=>assert.equal(adaptive(fixture,pins,pins,[{patch:"R3",work:"x",rows:300},{patch:"R4",work:"y",rows:300}]).nextBatch.rows,300));

test("target increases following a larger real session",()=>{const f={...fixture,sourceTarget:{trackedOriginalBlocks:5000},sessionEvidence:[{session:1,patch:"R2",reviewedRows:514,correctedRows:1,correctedIds:["x"]}]};assert.equal(adaptive(f,pins,pins).nextStretchTargetRows,1050)});
test("aggregate historical evidence becomes stale as a whole",()=>{const f={...fixture,recentEvidenceBaseline:{patches:["R1","R0"],reviewedRows:50,correctedRows:5}};const v=adaptive(f,{...pins,R0:"z"},{...pins,R0:"changed"},[{patch:"R1",work:"x",rows:25}]);assert.equal(v.recordedReviewRowsBoundToSnapshot,200);assert.equal(v.nextBatch.rows,25)});
