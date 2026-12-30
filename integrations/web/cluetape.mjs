// Import this module in a local development build only. No listener runs until startReview() is called.
let consoleActive = false;
export function startReview({ consoleLevels = false, network = false, detail = 'all', limit = 20000 } = {}) {
  if (!['errors', 'focus', 'all'].includes(detail) || !Number.isInteger(limit) || limit < 1 || limit > 20000)
    throw new RangeError('Choose errors, focus or all with an event limit from 1 to 20000.');
  if (consoleLevels && consoleActive) throw new Error('Stop the previous console trace first.');
  const restore = [];
  const events = [];
  let dropped = 0, filtered = 0, replaceFrom = 0, replaceFailure = 0, closed = false, observer, resources;
  const failure = (kind,status) => kind === 'error' || kind === 'rejection' || kind === 'consoleError' || status >= 400;
  const tag = value => typeof value === 'string' && /^[A-Za-z][A-Za-z0-9._-]{0,63}$/.test(value) ? value : undefined;
  function add(kind, label, durationMs = 0, status, now = performance.now()) {
    if (closed) return;
    if (!Number.isInteger(status) || status < 100 || status > 599) status = undefined;
    const important = failure(kind,status);
    if (!important && detail !== 'all' && (detail === 'errors' ||
        (kind !== 'click' && kind !== 'mark' && kind !== 'route' && kind !== 'longFrame' && kind !== 'consoleWarn' && durationMs < 800))) {
      filtered++;
      return;
    }
    let slot = events.length;
    if (slot === limit) {
      dropped++;
      if (!important) return;
      // Preserve a late error ahead of a normal event without rescanning the buffer.
      while (replaceFrom < limit && failure(events[replaceFrom].kind,events[replaceFrom].status)) replaceFrom++;
      if (replaceFrom < limit) slot = replaceFrom++;
      else if (status >= 500) {
        // Once every slot is an error, keep the same priority as the desktop index.
        // Each cursor crosses the buffer at most once over the entire trace.
        while (replaceFailure < limit && events[replaceFailure].status >= 500) replaceFailure++;
        if (replaceFailure === limit) return;
        slot = replaceFailure++;
      } else return;
    }
    events[slot] = { utcMs: Math.round(performance.timeOrigin + now), kind, label: tag(label),
      durationMs: Math.min(3600000, Math.max(0, Math.round(durationMs) || 0)), status };
  }
  const click = event => {
    const element = event.target?.closest?.('[data-review]');
    if (element && tag(element.dataset.review)) add('click', element.dataset.review);
  };
  const error = () => add('error');
  const rejection = () => add('rejection');
  if (detail !== 'errors') window.addEventListener('click', click, true);
  window.addEventListener('error', error);
  window.addEventListener('unhandledrejection', rejection);
  function observe(type, collect) {
    if (!globalThis.PerformanceObserver?.supportedEntryTypes?.includes(type)) return;
    let watcher;
    try {
      watcher = new PerformanceObserver(list => collect(list.getEntries()));
      watcher.observe({ type, buffered:false });
      return () => {
        // Drain queued entries even if stop() runs before the next observer task.
        try { collect(watcher.takeRecords?.() ?? []); }
        finally { watcher.disconnect(); }
      };
    } catch {
      watcher?.disconnect();
      return undefined;
    }
  }
  if (detail !== 'errors') observer = observe('long-animation-frame', entries => {
    for (const e of entries) add('longFrame', undefined, e.duration, undefined, e.startTime);
  });
  if (network) resources = observe('resource', entries => {
    for (const e of entries) {
      if (e.initiatorType === 'fetch' || e.initiatorType === 'xmlhttprequest')
        add(e.initiatorType === 'fetch' ? 'fetch' : 'xhr', undefined, e.duration, e.responseStatus, e.startTime);
    }
  });
  if (consoleLevels) {
    consoleActive = true;
    try {
      const levels = detail === 'errors' ? ['error'] : detail === 'focus' ? ['error','warn'] : ['error','warn','info','log','debug'];
      for (const name of levels) {
        const original = console[name];
        if (typeof original !== 'function') continue;
        const kind = name === 'error' ? 'consoleError' : name === 'warn' ? 'consoleWarn' : 'consoleLog';
        const wrapper = (...args) => {
          add(kind);
          return Reflect.apply(original, console, args);
        };
        console[name] = wrapper;
        restore.push(() => { if (console[name] === wrapper) console[name] = original; });
      }
    } catch (error) {
      stop();
      throw error;
    }
  }
  function stop() {
    if (!closed) {
      observer?.();
      resources?.();
      if (consoleLevels) {
        consoleActive = false;
        for (const undo of restore) undo();
      }
      window.removeEventListener('click', click, true);
      window.removeEventListener('error', error);
      window.removeEventListener('unhandledrejection', rejection);
      closed = true;
    }
    return { format: 'reviewkit-web/1', dropped, filtered, detail, consoleLevels: !!consoleLevels,
      networkRequested: !!network, network: !!resources, longFrames: !!observer,
      events: replaceFrom ? events.slice().sort((a,b) => a.utcMs - b.utcMs) : events.slice() };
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
      link.download = 'cluetape-web.json';
      link.click();
      setTimeout(() => URL.revokeObjectURL(uri), 10000);
    }
  };
}
