/** The submitted-date range of the enquiries table (EDP-28). Both ends are optional. */
export interface EnquiryFilters {
  readonly from?: Date;
  readonly to?: Date;
}
