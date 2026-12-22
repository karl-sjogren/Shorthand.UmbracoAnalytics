import { JSDOM } from 'jsdom';
import { afterEach, describe, expect, test, vi } from 'vitest';
import { ignoreStorageKey, init, type AnalyticsEventPayload } from './tracker.ts';

type TestContext = {
  win: Window;
  dispatch: (target: 'window' | 'document', type: string, init?: Record<string, unknown>) => void;
  script: HTMLScriptElement;
  sendBeacon: ReturnType<typeof vi.fn>;
  setVisibility: (state: DocumentVisibilityState) => void;
  setNow: (milliseconds: number) => void;
  sentPayloads: () => AnalyticsEventPayload[];
};

const createContext = (url = 'https://example.com/blog/post/', referrer = ''): TestContext => {
  const dom = new JSDOM('<!doctype html><html><body></body></html>', referrer ? { url, referrer } : { url });
  const win = dom.window as unknown as Window;

  let visibility: DocumentVisibilityState = 'visible';
  Object.defineProperty(win.document, 'visibilityState', { configurable: true, get: () => visibility });

  let now = 0;
  vi.spyOn(win.performance, 'now').mockImplementation(() => now);

  const sendBeacon = vi.fn((_url: string, _body: string) => true);
  Object.defineProperty(win.navigator, 'sendBeacon', { configurable: true, value: sendBeacon });

  const script = win.document.createElement('script');
  script.dataset.endpoint = '/_sua/e';
  script.dataset.contentKey = '5f2c3c4e-1111-4222-8333-944445555666';

  const dispatch = (target: 'window' | 'document', type: string, init: Record<string, unknown> = {}): void => {
    const event = new dom.window.Event(type);
    for(const [key, value] of Object.entries(init)) {
      Object.defineProperty(event, key, { value });
    }

    (target === 'window' ? dom.window : dom.window.document).dispatchEvent(event);
  };

  return {
    win,
    dispatch,
    script,
    sendBeacon,
    setVisibility: state => {
      visibility = state;
      dispatch('document', 'visibilitychange');
    },
    setNow: milliseconds => {
      now = milliseconds;
    },
    sentPayloads: () => sendBeacon.mock.calls.map(call => JSON.parse(call[1] as string) as AnalyticsEventPayload)
  };
};

describe('tracker', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  test('should send a pageview with path, content key, referrer and utm source', () => {
    const context = createContext('https://example.com/blog/post/?utm_source=newsletter', 'https://news.ycombinator.com/');

    init(context.script, context.win);

    expect(context.sendBeacon).toHaveBeenCalledWith('/_sua/e', expect.any(String));
    expect(context.sentPayloads()).toEqual([{
      type: 'pageview',
      path: '/blog/post/',
      contentKey: '5f2c3c4e-1111-4222-8333-944445555666',
      referrer: 'https://news.ycombinator.com/',
      utmSource: 'newsletter'
    }]);
  });

  test('should use the ref parameter when there is no utm source', () => {
    const context = createContext('https://example.com/?ref=mastodon');

    init(context.script, context.win);

    expect(context.sentPayloads()[0].utmSource).toBe('mastodon');
  });

  test('should send the status code from the script element', () => {
    const context = createContext('https://example.com/missing/');
    context.script.dataset.statusCode = '404';

    init(context.script, context.win);

    expect(context.sentPayloads()[0].statusCode).toBe(404);
  });

  test('should leave out a status code that is not a number', () => {
    const context = createContext();
    context.script.dataset.statusCode = 'abc';

    init(context.script, context.win);

    expect(context.sentPayloads()[0]).not.toHaveProperty('statusCode');
  });

  test('should fall back to fetch when sendBeacon is refused', () => {
    const context = createContext();
    context.sendBeacon.mockReturnValue(false);
    const fetchMock = vi.fn(() => Promise.resolve(new Response()));
    Object.defineProperty(context.win, 'fetch', { configurable: true, value: fetchMock });

    init(context.script, context.win);

    expect(fetchMock).toHaveBeenCalledWith('/_sua/e', expect.objectContaining({ method: 'POST', keepalive: true }));
  });

  test('should not track without an endpoint', () => {
    const context = createContext();
    delete context.script.dataset.endpoint;

    init(context.script, context.win);

    expect(context.sendBeacon).not.toHaveBeenCalled();
  });

  test('should not track when visits are ignored in this browser', () => {
    const context = createContext();
    context.win.localStorage.setItem(ignoreStorageKey, 'true');

    init(context.script, context.win);

    expect(context.sendBeacon).not.toHaveBeenCalled();
  });

  test('should not track automated browsers', () => {
    const context = createContext();
    Object.defineProperty(context.win.navigator, 'webdriver', { configurable: true, value: true });

    init(context.script, context.win);

    expect(context.sendBeacon).not.toHaveBeenCalled();
  });

  test('should wait for a prerendered page to be shown', () => {
    const context = createContext();
    Object.defineProperty(context.win.document, 'prerendering', { configurable: true, value: true });

    init(context.script, context.win);
    expect(context.sendBeacon).not.toHaveBeenCalled();

    context.dispatch('document', 'prerenderingchange');
    expect(context.sentPayloads().map(payload => payload.type)).toEqual(['pageview']);
  });

  test('should only count visible time as engagement', () => {
    const context = createContext();
    init(context.script, context.win);

    context.setNow(4000);
    context.setVisibility('hidden');

    context.setNow(60000);
    context.setVisibility('visible');

    context.setNow(66000);
    context.dispatch('window', 'pagehide');

    const engagement = context.sentPayloads().filter(payload => payload.type === 'engagement');
    expect(engagement).toEqual([
      { type: 'engagement', path: '/blog/post/', engagedMs: 4000 },
      { type: 'engagement', path: '/blog/post/', engagedMs: 6000 }
    ]);
  });

  test('should not send empty engagement when the page is hidden twice', () => {
    const context = createContext();
    init(context.script, context.win);

    context.setNow(1500);
    context.setVisibility('hidden');
    context.dispatch('window', 'pagehide');

    expect(context.sentPayloads().filter(payload => payload.type === 'engagement')).toHaveLength(1);
  });

  test('should send a new pageview when restored from the back forward cache', () => {
    const context = createContext();
    init(context.script, context.win);

    context.dispatch('window', 'pageshow', { persisted: true });

    expect(context.sentPayloads().map(payload => payload.type)).toEqual(['pageview', 'pageview']);
  });
});
