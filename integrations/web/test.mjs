import { startReview } from './reviewkit.mjs';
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
console.log('PASS · livelli console, rete, disattivazione e riservatezza');
console.log('PASS · etichette, durata, stato HTTP, rimozione listener e assenza di testo libero');
