export type AnalyticsPeriod = 'today' | 'last7Days' | 'last30Days' | 'thisMonth' | 'last12Months' | 'custom';

export type DateRange = {
  from: string;
  to: string;
};

export const periods: AnalyticsPeriod[] = ['today', 'last7Days', 'last30Days', 'thisMonth', 'last12Months', 'custom'];

/**
 * Formats a date as yyyy-MM-dd using its local date parts.
 */
export const toIsoDate = (date: Date): string =>
  `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;

/**
 * Parses yyyy-MM-dd or yyyy-MM-ddTHH:mm:ss as a local date, since the server sends dates in the site's time zone without an offset.
 */
export const parseLocalDate = (value: string): Date => {
  const [datePart, timePart = '00:00:00'] = value.split('T');
  const [year, month, day] = datePart.split('-').map(Number);
  const [hour, minute] = timePart.split(':').map(Number);

  return new Date(year, month - 1, day, hour, minute);
};

export const getPeriodRange = (period: Exclude<AnalyticsPeriod, 'custom'>, today: Date): DateRange => {
  const to = toIsoDate(today);

  switch(period) {
    case 'today':
      return { from: to, to };
    case 'last7Days':
      return { from: toIsoDate(addDays(today, -6)), to };
    case 'last30Days':
      return { from: toIsoDate(addDays(today, -29)), to };
    case 'thisMonth':
      return { from: toIsoDate(new Date(today.getFullYear(), today.getMonth(), 1)), to };
    case 'last12Months':
      return { from: toIsoDate(new Date(today.getFullYear(), today.getMonth() - 11, 1)), to };
  }
};

export const getRangeDays = (range: DateRange): number => {
  const from = parseLocalDate(range.from);
  const to = parseLocalDate(range.to);

  return Math.round((to.getTime() - from.getTime()) / 86_400_000) + 1;
};

export const isValidRange = (range: Partial<DateRange>): range is DateRange =>
  !!range.from && !!range.to && range.from <= range.to;

const addDays = (date: Date, days: number): Date =>
  new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);

const pad = (value: number): string =>
  value.toString().padStart(2, '0');
