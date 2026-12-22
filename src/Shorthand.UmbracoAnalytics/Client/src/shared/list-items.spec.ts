import { describe, expect, test } from 'vitest';
import { filterCountries, formatDimensionValue, formatStatusCode, toErrorPageItems, toStatusCodeItems, toTopPageItems } from './list-items.ts';

const localize = (key: string) => key;

describe('list-items', () => {
  test('should show a missing source as direct', () => {
    expect(formatDimensionValue('Source', null, localize)).toBe('shorthandAnalytics_direct');
  });

  test('should show other missing values as unknown', () => {
    expect(formatDimensionValue('Browser', null, localize)).toBe('shorthandAnalytics_unknown');
  });

  test('should only show time on page for pages with engagement', () => {
    const items = toTopPageItems([
      { path: '/a/', contentKey: null, visitors: 2, pageviews: 3, averageTimeOnPageSeconds: 65 },
      { path: '/b/', contentKey: null, visitors: 1, pageviews: 1, averageTimeOnPageSeconds: 0 }
    ]);

    expect(items).toEqual([
      { label: '/a/', value: 2, detail: '1m 05s' },
      { label: '/b/', value: 1, detail: undefined }
    ]);
  });

  test('should show status codes with their reason phrase', () => {
    expect(formatStatusCode(404, localize)).toBe('404 Not Found');
    expect(formatStatusCode(500, localize)).toBe('500 Internal Server Error');
  });

  test('should show status codes without a known reason phrase as the number only', () => {
    expect(formatStatusCode(418, localize)).toBe('418');
  });

  test('should show a missing status code as unknown', () => {
    expect(formatStatusCode(null, localize)).toBe('shorthandAnalytics_unknown');
  });

  test('should rank status codes by pageviews', () => {
    const items = toStatusCodeItems([
      { statusCode: 200, visitors: 3, pageviews: 7 },
      { statusCode: null, visitors: 1, pageviews: 1 }
    ], localize);

    expect(items).toEqual([
      { label: '200 OK', value: 7 },
      { label: 'shorthandAnalytics_unknown', value: 1 }
    ]);
  });

  test('should show error pages with their status code', () => {
    const items = toErrorPageItems([{ path: '/missing/', statusCode: 404, visitors: 2, pageviews: 5 }]);

    expect(items).toEqual([{ label: '/missing/', value: 5, detail: '404' }]);
  });

  test('should find countries by code and by name', () => {
    const countries = [
      { value: 'SE', visitors: 3, visits: 4 },
      { value: 'NO', visitors: 2, visits: 2 },
      { value: null, visitors: 1, visits: 1 }
    ];

    expect(filterCountries(countries, 'se', localize).map(country => country.value)).toEqual(['SE']);
    expect(filterCountries(countries, ` ${formatDimensionValue('Country', 'NO', localize).slice(0, 3)} `, localize).map(country => country.value)).toEqual(['NO']);
  });

  test('should keep every country without a search', () => {
    const countries = [{ value: null, visitors: 1, visits: 1 }];

    expect(filterCountries(countries, '  ', localize)).toBe(countries);
  });
});
