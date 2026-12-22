export type AnalyticsEventPayload = {
  type: 'pageview' | 'engagement';
  path: string;
  contentKey?: string;
  statusCode?: number;
  referrer?: string;
  utmSource?: string;
  engagedMs?: number;
};

export const ignoreStorageKey = 'sua_ignore';

type PrerenderingDocument = Document & { prerendering?: boolean };

/**
 * Starts tracking the current page. The script element carries the endpoint, the Umbraco content key and the response status code.
 */
export const init = (script = document.currentScript as HTMLScriptElement | null, win: Window = window): void => {
  const endpoint = script?.dataset.endpoint;
  if(!endpoint || shouldIgnore(win)) {
    return;
  }

  const tracker = createTracker(endpoint, script?.dataset.contentKey || undefined, parseStatusCode(script?.dataset.statusCode), win);

  // Prerendered pages may never be shown, wait until the visitor actually sees them
  if((win.document as PrerenderingDocument).prerendering) {
    win.document.addEventListener('prerenderingchange', () => tracker.start(), { once: true });
    return;
  }

  tracker.start();
};

const shouldIgnore = (win: Window): boolean => {
  if(win.navigator.webdriver) {
    return true;
  }

  try {
    return win.localStorage.getItem(ignoreStorageKey) === 'true';
  } catch {
    return false;
  }
};

const parseStatusCode = (value: string | undefined): number | undefined => {
  const statusCode = Number(value);
  return value && Number.isInteger(statusCode) ? statusCode : undefined;
};

const createTracker = (endpoint: string, contentKey: string | undefined, statusCode: number | undefined, win: Window) => {
  const path = win.location.pathname;
  let engagedMs = 0;
  let visibleSince: number | null = null;

  const send = (payload: AnalyticsEventPayload): void => {
    const body = JSON.stringify(payload);
    if(typeof win.navigator.sendBeacon === 'function' && win.navigator.sendBeacon(endpoint, body)) {
      return;
    }

    win.fetch(endpoint, { method: 'POST', body, keepalive: true, credentials: 'same-origin' }).catch(() => undefined);
  };

  const startVisibleTimer = (): void => {
    visibleSince = win.document.visibilityState === 'visible' ? win.performance.now() : null;
  };

  const stopVisibleTimer = (): void => {
    if(visibleSince !== null) {
      engagedMs += win.performance.now() - visibleSince;
      visibleSince = null;
    }
  };

  const sendPageview = (): void => {
    const params = new URLSearchParams(win.location.search);
    send({
      type: 'pageview',
      path,
      contentKey,
      statusCode,
      referrer: win.document.referrer || undefined,
      utmSource: params.get('utm_source') ?? params.get('ref') ?? undefined
    });
  };

  // Only time the page was visible counts, and only the time since the last flush is sent
  const flushEngagement = (): void => {
    stopVisibleTimer();

    const milliseconds = Math.round(engagedMs);
    engagedMs = 0;

    if(milliseconds > 0) {
      send({ type: 'engagement', path, engagedMs: milliseconds });
    }
  };

  const start = (): void => {
    sendPageview();
    startVisibleTimer();

    win.document.addEventListener('visibilitychange', () => {
      if(win.document.visibilityState === 'hidden') {
        flushEngagement();
      } else {
        startVisibleTimer();
      }
    });

    win.addEventListener('pagehide', flushEngagement);
    win.addEventListener('pageshow', event => {
      if(event.persisted) {
        sendPageview();
        startVisibleTimer();
      }
    });
  };

  return { start };
};
