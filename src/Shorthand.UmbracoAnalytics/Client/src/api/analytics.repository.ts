import { UMB_AUTH_CONTEXT } from '@umbraco-cms/backoffice/auth';
import { UmbControllerBase } from '@umbraco-cms/backoffice/class-api';
import { tryExecute } from '@umbraco-cms/backoffice/resources';
import type {
  AnalyticsBreakdownItem,
  AnalyticsDimension,
  AnalyticsErrorPage,
  AnalyticsInterval,
  AnalyticsListRequest,
  AnalyticsQuery,
  AnalyticsStatusCodeItem,
  AnalyticsSummary,
  AnalyticsTimeseriesPoint,
  AnalyticsTopPage,
  AnalyticsVisitorTotals
} from './types.ts';

type QueryParameters = Record<string, string | number | undefined>;

type TokenAuthContext = { getLatestToken: () => Promise<string> };

export const apiBasePath = '/umbraco/management/api/v1/shorthand-umbraco-analytics';

/**
 * Calls the analytics Management API with the backoffice's authentication.
 * Failed requests show the backoffice's error notification and resolve to undefined.
 */
export class AnalyticsRepository extends UmbControllerBase {
  getSummary(query: AnalyticsQuery) {
    return this.#get<AnalyticsSummary>('summary', query);
  }

  getVisitorTotals(contentKey?: string) {
    return this.#get<AnalyticsVisitorTotals>('visitor-totals', { contentKey });
  }

  getTimeseries(query: AnalyticsQuery, interval?: AnalyticsInterval) {
    return this.#get<AnalyticsTimeseriesPoint[]>('timeseries', { ...query, interval });
  }

  getTopPages(query: AnalyticsQuery, list: AnalyticsListRequest) {
    return this.#get<AnalyticsTopPage[]>('pages', { from: query.from, to: query.to, ...list });
  }

  getStatusCodes(query: AnalyticsQuery) {
    return this.#get<AnalyticsStatusCodeItem[]>('status-codes', query);
  }

  getErrorPages(query: AnalyticsQuery, list: AnalyticsListRequest) {
    return this.#get<AnalyticsErrorPage[]>('error-pages', { ...query, ...list });
  }

  getBreakdown(query: AnalyticsQuery, dimension: AnalyticsDimension, list: AnalyticsListRequest) {
    return this.#get<AnalyticsBreakdownItem[]>('breakdown', { ...query, dimension, ...list });
  }

  getCurrentVisitors() {
    return this.#get<number>('current-visitors', {});
  }

  async #get<T>(path: string, parameters: QueryParameters): Promise<T | undefined> {
    const { data, error } = await tryExecute(this, this.#fetch<T>(path, parameters));
    return error ? undefined : data;
  }

  async #fetch<T>(path: string, parameters: QueryParameters): Promise<{ data: T }> {
    const authContext = await this.getContext(UMB_AUTH_CONTEXT);
    const configuration = authContext?.getOpenApiConfiguration();

    const url = new URL(`${configuration?.base ?? ''}${apiBasePath}/${path}`, window.location.origin);
    for(const [name, value] of Object.entries(parameters)) {
      if(value !== undefined) {
        url.searchParams.set(name, String(value));
      }
    }

    const headers: Record<string, string> = { Accept: 'application/json' };
    if(hasLatestToken(authContext)) {
      headers.Authorization = `Bearer ${await authContext.getLatestToken()}`;
    }

    const response = await fetch(url, {
      credentials: configuration?.credentials ?? 'include',
      headers
    });

    if(!response.ok) {
      const problem = await response.json().catch(() => undefined) as { detail?: string } | undefined;
      throw new Error(problem?.detail ?? `${response.status} ${response.statusText}`);
    }

    return { data: await response.json() as T };
  }
}

// Umbraco 17 and 18 require a bearer token next to the cookie, Umbraco 19 only uses the cookie and has no token
const hasLatestToken = (authContext: unknown): authContext is TokenAuthContext =>
  typeof (authContext as Partial<TokenAuthContext> | undefined)?.getLatestToken === 'function';
