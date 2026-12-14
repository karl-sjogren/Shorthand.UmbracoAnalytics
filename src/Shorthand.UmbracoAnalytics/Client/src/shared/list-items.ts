import type { AnalyticsBreakdownItem, AnalyticsDimension, AnalyticsTopPage } from '../api/types.ts';
import type { BarListItem } from '../components/bar-list.element.ts';
import { formatDuration } from './format.ts';

export type Localize = (key: string) => string;

const regionNames = new Intl.DisplayNames(undefined, { type: 'region' });

export const toTopPageItems = (pages: AnalyticsTopPage[]): BarListItem[] =>
  pages.map(page => ({
    label: page.path,
    value: page.visitors,
    detail: page.averageTimeOnPageSeconds > 0 ? formatDuration(page.averageTimeOnPageSeconds) : undefined
  }));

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
