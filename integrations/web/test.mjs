import { startReview } from './reviewkit.mjs';
import assert from 'node:assert/strict';
globalThis.window = new EventTarget();
let observer;
globalThis.PerformanceObserver = class {
  static supportedEntryTypes = ['long-animation-frame'];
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
console.log('PASS · etichette, durata, stato HTTP, rimozione listener e assenza di testo libero');
