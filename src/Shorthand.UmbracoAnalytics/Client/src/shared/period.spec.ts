import { describe, expect, test } from 'vitest';
import { getPeriodRange, getRangeDays, isValidRange, parseLocalDate, toIsoDate } from './period.ts';

describe('period', () => {
  const today = new Date(2026, 11, 13, 15, 30);

  test('should format dates using local date parts', () => {
    expect(toIsoDate(new Date(2026, 0, 5, 23, 59))).toBe('2026-01-05');
  });

  test('should parse server dates as local time', () => {
    const date = parseLocalDate('2026-12-07T09:00:00');

    expect(date.getFullYear()).toBe(2026);
    expect(date.getMonth()).toBe(11);
    expect(date.getDate()).toBe(7);
    expect(date.getHours()).toBe(9);
  });

  test.each([
    ['today', '2026-12-13', '2026-12-13'],
    ['last7Days', '2026-12-07', '2026-12-13'],
    ['last30Days', '2026-11-14', '2026-12-13'],
    ['thisMonth', '2026-12-01', '2026-12-13'],
    ['last12Months', '2026-01-01', '2026-12-13']
  ] as const)('should calculate the %s range', (period, from, to) => {
    expect(getPeriodRange(period, today)).toEqual({ from, to });
  });

  test('should count range days inclusively', () => {
    expect(getRangeDays({ from: '2026-12-07', to: '2026-12-13' })).toBe(7);
    expect(getRangeDays({ from: '2026-03-28', to: '2026-03-30' })).toBe(3);
  });

  test('should reject incomplete or reversed ranges', () => {
    expect(isValidRange({ from: '2026-12-13', to: '2026-12-01' })).toBe(false);
    expect(isValidRange({ from: '2026-12-13' })).toBe(false);
    expect(isValidRange({ from: '2026-12-01', to: '2026-12-13' })).toBe(true);
  });
});
