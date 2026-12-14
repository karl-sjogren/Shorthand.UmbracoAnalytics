import { describe, expect, test } from 'vitest';
import { formatDuration, getChange, getNiceMaximum } from './format.ts';

describe('format', () => {
  test.each([
    [0, '0s'],
    [44.6, '45s'],
    [185, '3m 05s'],
    [3720, '1h 02m']
  ])('should format %d seconds as %s', (seconds, expected) => {
    expect(formatDuration(seconds)).toBe(expected);
  });

  test('should calculate relative change', () => {
    expect(getChange(150, 100)).toBe(0.5);
    expect(getChange(50, 100)).toBe(-0.5);
  });

  test('should not calculate change without a previous value', () => {
    expect(getChange(10, 0)).toBeNull();
  });

  test.each([
    [0, 4, 4],
    [3, 4, 4],
    [17, 4, 20],
    [230, 4, 400],
    [1234, 4, 2000],
    [90, 4, 100]
  ])('should round %d up to a nice maximum', (value, tickCount, expected) => {
    expect(getNiceMaximum(value, tickCount)).toBe(expected);
  });
});
