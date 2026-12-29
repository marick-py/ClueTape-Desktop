// Import this module in a local development build only. No listener runs until startReview() is called.
export function startReview() {
  const events = [];
  let dropped = 0, closed = false, observer;
  const tag = value => typeof value === 'string' && /^[A-Za-z][A-Za-z0-9._-]{0,63}$/.test(value) ? value : undefined;
  function add(kind, label, durationMs = 0, status, now = performance.now()) {
    if (closed) return;
    if (events.length === 20000) { dropped++; return; }
    events.push({ utcMs: Math.round(performance.timeOrigin + now), kind, label: tag(label),
      durationMs: Math.min(3600000, Math.max(0, Math.round(durationMs) || 0)),
      status: Number.isInteger(status) && status >= 100 && status <= 599 ? status : undefined });
  }
  const click = event => {
    const element = event.target?.closest?.('[data-review]');
    if (element && tag(element.dataset.review)) add('click', element.dataset.review);
  };
  const error = () => add('error');
  const rejection = () => add('rejection');
  window.addEventListener('click', click, true);
  window.addEventListener('error', error);
  window.addEventListener('unhandledrejection', rejection);
  if (globalThis.PerformanceObserver?.supportedEntryTypes?.includes('long-animation-frame')) {
    observer = new PerformanceObserver(list => {
      for (const e of list.getEntries()) add('longFrame', undefined, e.duration, undefined, e.startTime);
    });
    observer.observe({type:'long-animation-frame', buffered:false});
  }
  function stop() {
    if (!closed) {
      observer?.disconnect();
      window.removeEventListener('click', click, true);
      window.removeEventListener('error', error);
      window.removeEventListener('unhandledrejection', rejection);
      closed = true;
    }
    return { format: 'reviewkit-web/1', dropped, events: events.slice() };
  }
  return {
    mark: name => add('mark',name), route: name => add('route', name),
    request(name) {
      const t = performance.now();
      let done = false;
      return status => { if (!done) add('http',name,performance.now()-t,status,t); done = true; };
    },
    stop,
    download() {
      const uri = URL.createObjectURL(new Blob([JSON.stringify(stop())], {type:'application/json'}));
      const link = document.createElement('a');
      link.href = uri;
      link.download = 'reviewkit-web.json';
      link.click();
      setTimeout(() => URL.revokeObjectURL(uri), 10000);
    }
  };
}
