import { startReview } from './cluetape.mjs';
import assert from 'node:assert/strict';
globalThis.window = new EventTarget();
let observer;
globalThis.PerformanceObserver = class {
  static supportedEntryTypes = ['long-animation-frame','resource'];
  constructor(fn) { this.fn = fn; observer = this; }
  observe() {}
  disconnect(){ this.stopped = true; }
};
let session=startReview();
session.route('Conversation');
session.mark('https://example.test?auth=PRIVATE');
const end=session.request('openChat');
end(204); end(403);
const error=new Event('error');error.message='PRIVATE';window.dispatchEvent(error);
const click=new Event('click');
window.closest=()=>({dataset:{review:'OpenSidebar'},value:'PRIVATE'});
window.dispatchEvent(click);
observer.fn({getEntries:()=>[{duration:96.6,startTime:5,sourceURL:'PRIVATE'}]});
const log=session.stop();
assert.deepEqual(log.events.map(e=>e.kind),['route','mark','http','error','click','longFrame']);
assert.equal(log.events[2].status,204);
assert.equal(log.events[4].label,'OpenSidebar');
assert.equal(log.events[5].durationMs,97);
assert.equal(JSON.stringify(log).includes('PRIVATE'),false);
session.mark('afterStop');
assert.equal(session.stop().events.length,6);
assert.ok(observer.stopped);
const warn = console.warn;
let seen;
console.warn = arg => { seen = arg; return 123; };
const stub = console.warn;
try {
  const full = startReview({ consoleLevels:true, network:true });
  assert.throws(() => startReview({consoleLevels:true}));
  assert.equal(console.warn('PRIVATE'),123);
  assert.equal(seen,'PRIVATE');
  observer.fn({getEntries:()=>[
    {initiatorType:'fetch',name:'https://test/PRIVATE',duration:2.9,responseStatus:503,startTime:8},
    {initiatorType:'xmlhttprequest',name:'PRIVATE',duration:9,responseStatus:0,startTime:10},
    {initiatorType:'img',name:'PRIVATE'}
  ]});
  const data = full.stop();
  assert.equal(console.warn,stub);
  assert.ok(observer.stopped);
  assert.deepEqual(data.events.map(e=>e.kind),['consoleWarn','fetch','xhr']);
  assert.equal(data.events[1].status,503);
  assert.equal(data.events[2].status,undefined);
  assert.equal(JSON.stringify(data).includes('PRIVATE'),false);
  full.stop();
} finally { console.warn = warn; }
assert.throws(() => startReview({detail:'raw'}), RangeError);
assert.throws(() => startReview({limit:0}), RangeError);
const errors = startReview({detail:'errors', limit:2});
errors.request('ok')(200);
errors.mark('mark');
errors.request('Save')(500);
window.dispatchEvent(new Event('error'));
const errorLog = errors.stop();
assert.deepEqual(errorLog.events.map(e => e.kind), ['http','error']);
assert.equal(errorLog.filtered,2);
assert.equal(errorLog.dropped,0);
const focused = startReview({detail:'focus', limit:3, network:true});
focused.mark('first');
focused.route('Settings');
focused.request('fast')(204);
observer.fn({getEntries:()=>[{initiatorType:'fetch',duration:801,responseStatus:200,startTime:8}]});
focused.request('failed')(500);
focused.mark('last');
window.dispatchEvent(new Event('error'));
const focusedLog = focused.stop();
assert.equal(focusedLog.events.length,3);
assert.equal(focusedLog.filtered,1);
assert.equal(focusedLog.dropped,3);
assert.equal(focusedLog.events.filter(e => e.status===500 || e.kind==='error').length,2);
assert.ok(focusedLog.events.some(e => e.durationMs===801));
const crowded = startReview({detail:'errors', limit:3});
crowded.request('first')(502);
window.dispatchEvent(new Event('error'));
crowded.request('BadRequest')(400);
crowded.request('Store')(503);
crowded.request('Save')(500);
window.dispatchEvent(new Event('error'));
crowded.request('Retry')(504);
const kept = crowded.stop();
assert.equal(kept.dropped,4);
assert.deepEqual(kept.events.map(e=>e.status).sort(),[500,502,503]);
assert.equal(kept.events.length,3);
const originalDebug = console.debug;
const sparse = startReview({ network:true, consoleLevels:true, detail:'errors' });
assert.equal(console.debug, originalDebug);
observer.takeRecords=()=>[{initiatorType:'fetch',duration:410,responseStatus:504,startTime:12,name:'PRIVATE'}];
const flushed = sparse.stop();
assert.equal(flushed.longFrames,false);
assert.deepEqual(flushed.events.map(e=>e.status),[504]);
assert.equal(JSON.stringify(flushed).includes('PRIVATE'),false);
assert.ok(observer.stopped);
assert.equal(sparse.stop().events.length,1);
globalThis.PerformanceObserver = class {
  static supportedEntryTypes = ['resource'];
  observe() { throw new Error('Test rejection'); }
  disconnect() {}
};
const restricted = startReview({network:true,consoleLevels:true});
restricted.mark('Save');
const unavailable = restricted.stop();
assert.equal(unavailable.networkRequested, true);
assert.equal(unavailable.network,false);
assert.equal(unavailable.events[0].label,'Save');
assert.equal(console.warn,warn);
console.log('PASS · queued requests, unavailable observers and lightweight console filters');
console.log('PASS · source filters, slow requests and late 5xx errors even at capacity');
console.log('PASS · console levels, network, teardown and privacy');
console.log('PASS · labels, duration, HTTP status, listener cleanup and no free text');
