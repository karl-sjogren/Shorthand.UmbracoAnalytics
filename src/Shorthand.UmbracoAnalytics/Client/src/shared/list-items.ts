import type { AnalyticsBreakdownItem, AnalyticsDimension, AnalyticsErrorPage, AnalyticsStatusCodeItem, AnalyticsTopPage } from '../api/types.ts';
import type { BarListItem } from '../components/bar-list.element.ts';
import { formatDuration } from './format.ts';

export type Localize = (key: string) => string;

const regionNames = new Intl.DisplayNames(undefined, { type: 'region' });

// Reason phrases are part of HTTP itself, so they are shown in English like in browser developer tools
const reasonPhrases: Record<number, string> = {
  200: 'OK',
  301: 'Moved Permanently',
  302: 'Found',
  304: 'Not Modified',
  400: 'Bad Request',
  401: 'Unauthorized',
  403: 'Forbidden',
  404: 'Not Found',
  410: 'Gone',
  429: 'Too Many Requests',
  500: 'Internal Server Error',
  502: 'Bad Gateway',
  503: 'Service Unavailable',
  504: 'Gateway Timeout'
};

export const toTopPageItems = (pages: AnalyticsTopPage[]): BarListItem[] =>
  pages.map(page => ({
    label: page.path,
    value: page.visitors,
    detail: page.averageTimeOnPageSeconds > 0 ? formatDuration(page.averageTimeOnPageSeconds) : undefined
  }));

export const toStatusCodeItems = (items: AnalyticsStatusCodeItem[], localize: Localize): BarListItem[] =>
  items.map(item => ({
    label: formatStatusCode(item.statusCode, localize),
    value: item.pageviews
  }));

export const toErrorPageItems = (pages: AnalyticsErrorPage[]): BarListItem[] =>
  pages.map(page => ({
    label: page.path,
    value: page.pageviews,
    detail: String(page.statusCode)
  }));

export const formatStatusCode = (statusCode: number | null, localize: Localize): string => {
  if(statusCode === null) {
    return localize('shorthandAnalytics_unknown');
  }

  const reasonPhrase = reasonPhrases[statusCode];
  return reasonPhrase ? `${statusCode} ${reasonPhrase}` : String(statusCode);
};

export const toBreakdownItems = (dimension: AnalyticsDimension, items: AnalyticsBreakdownItem[], localize: Localize): BarListItem[] =>
  items.map(item => ({
    label: formatDimensionValue(dimension, item.value, localize),
    value: item.visitors
  }));

/**
 * Countries are stored as codes but shown as names, so they are searched by both on the client instead of on the server.
 */
export const isSearchedOnClient = (dimension: AnalyticsDimension | undefined): boolean =>
  dimension === 'Country';

export const filterCountries = (items: AnalyticsBreakdownItem[], search: string, localize: Localize): AnalyticsBreakdownItem[] => {
  const needle = search.trim().toLocaleLowerCase();
  if(needle === '') {
    return items;
  }

  return items.filter(item => item.value !== null
    && (item.value.toLocaleLowerCase().includes(needle) || formatDimensionValue('Country', item.value, localize).toLocaleLowerCase().includes(needle)));
};

export const formatDimensionValue = (dimension: AnalyticsDimension, value: string | null, localize: Localize): string => {
  if(value === null) {
    return localize(dimension === 'Source' ? 'shorthandAnalytics_direct' : 'shorthandAnalytics_unknown');
  }

  if(dimension === 'Country') {
    return regionNames.of(value) ?? value;
  }

  return value;
};
