// Mirrors the records in Shorthand.UmbracoAnalytics/Reporting/AnalyticsModels.cs

export type AnalyticsTotals = {
  uniqueVisitors: number;
  pageviews: number;
  visits: number;
  bounceRate: number;
  averageVisitDurationSeconds: number;
  averageTimeOnPageSeconds: number;
};

export type AnalyticsSummary = {
  current: AnalyticsTotals;
  previous: AnalyticsTotals;
};

export type AnalyticsVisitorTotals = {
  today: number;
  thisWeek: number;
  thisMonth: number;
};

export type AnalyticsInterval = 'Hour' | 'Day' | 'Month';

export type AnalyticsTimeseriesPoint = {
  start: string;
  visitors: number;
  pageviews: number;
};

export type AnalyticsTopPage = {
  path: string;
  contentKey: string | null;
  visitors: number;
  pageviews: number;
  averageTimeOnPageSeconds: number;
};

export type AnalyticsStatusCodeItem = {
  statusCode: number | null;
  visitors: number;
  pageviews: number;
};

export type AnalyticsErrorPage = {
  path: string;
  statusCode: number;
  visitors: number;
  pageviews: number;
};

export type AnalyticsDimension = 'Source' | 'Country' | 'Device' | 'Browser' | 'OperatingSystem' | 'EntryPage' | 'ExitPage';

export type AnalyticsBreakdownItem = {
  value: string | null;
  visitors: number;
  visits: number;
};

export type AnalyticsQuery = {
  from: string;
  to: string;
  contentKey?: string;
};

export type AnalyticsListRequest = {
  limit: number;
  offset?: number;
  search?: string;
};
