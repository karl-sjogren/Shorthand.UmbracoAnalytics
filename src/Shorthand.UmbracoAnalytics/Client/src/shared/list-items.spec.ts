import { describe, expect, test } from 'vitest';
import { filterCountries, formatDimensionValue, toTopPageItems } from './list-items.ts';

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
