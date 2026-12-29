import { ClassLevel, EnquiryChannel, EnquiryStatus } from '../../web-api-client';

/** The filters of the enquiries table (EDP-28). Every filter is optional. */
export interface EnquiryFilters {
  readonly level?: ClassLevel;
  readonly status?: EnquiryStatus;
  readonly channel?: EnquiryChannel;
  readonly officer?: string;
  readonly from?: Date;
  readonly to?: Date;
}
