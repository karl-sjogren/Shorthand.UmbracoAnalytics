/**
 * Formats a duration like 45s, 3m 05s or 1h 02m.
 */
export const formatDuration = (seconds: number): string => {
  const total = Math.round(seconds);
  if(total < 60) {
    return `${total}s`;
  }

  const minutes = Math.floor(total / 60);
  if(minutes < 60) {
    return `${minutes}m ${pad(total % 60)}s`;
  }

  return `${Math.floor(minutes / 60)}h ${pad(minutes % 60)}m`;
};

export const formatNumber = (value: number, locale?: string): string =>
  new Intl.NumberFormat(locale).format(value);

export const formatPercent = (value: number, locale?: string): string =>
  new Intl.NumberFormat(locale, { style: 'percent', maximumFractionDigits: 0 }).format(value);

/**
 * The relative change from the previous value, or null when there is nothing to compare with.
 */
export const getChange = (current: number, previous: number): number | null => {
  if(previous === 0) {
    return null;
  }

  return (current - previous) / previous;
};

/**
 * Rounds a maximum up to a 1, 2, 2.5 or 5 step so axis ticks land on readable numbers.
 */
export const getNiceMaximum = (value: number, tickCount: number): number => {
  if(value <= 0) {
    return tickCount;
  }

  const rawStep = value / tickCount;
  const magnitude = 10 ** Math.floor(Math.log10(rawStep));
  const step = [1, 2, 2.5, 5, 10].map(factor => factor * magnitude).find(candidate => candidate >= rawStep) ?? 10 * magnitude;

  return Math.max(step, Math.ceil(step)) * tickCount;
};

const pad = (value: number): string =>
  value.toString().padStart(2, '0');
