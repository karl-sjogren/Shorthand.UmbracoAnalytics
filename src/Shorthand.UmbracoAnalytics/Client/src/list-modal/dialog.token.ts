import { UmbModalToken } from '@umbraco-cms/backoffice/modal';
import type { AnalyticsDimension, AnalyticsQuery } from '../api/types.ts';

export type ShorthandAnalyticsListModalData = {
  headline: string;
  labelHeading: string;
  valueHeading: string;
  query: AnalyticsQuery;

  /** Lists top pages when left out. */
  dimension?: AnalyticsDimension;
};

export const SHORTHAND_ANALYTICS_LIST_MODAL = new UmbModalToken<ShorthandAnalyticsListModalData, never>('Shorthand.UmbracoAnalytics.Modal.List', {
  modal: {
    type: 'sidebar',
    size: 'medium'
  }
});
