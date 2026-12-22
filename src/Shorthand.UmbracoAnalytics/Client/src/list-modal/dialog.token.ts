import { UmbModalToken } from '@umbraco-cms/backoffice/modal';
import type { AnalyticsDimension, AnalyticsQuery } from '../api/types.ts';

export type ShorthandAnalyticsListModalData = {
  headline: string;
  labelHeading: string;
  valueHeading: string;
  query: AnalyticsQuery;

  /** Lists top pages when left out. */
  dimension?: AnalyticsDimension;

  /** Lists pages served with an error status code instead of top pages, when there is no dimension. */
  errorPages?: boolean;
};

export const SHORTHAND_ANALYTICS_LIST_MODAL = new UmbModalToken<ShorthandAnalyticsListModalData, never>('Shorthand.UmbracoAnalytics.Modal.List', {
  modal: {
    type: 'sidebar',
    size: 'medium'
  }
});
