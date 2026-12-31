import { EnquiryStatus } from '../../web-api-client';

/** An enrolled, rejected or closed enquiry is finished: it takes no more steps, follow-ups or decisions (EnquiryRules on the server). */
export const isFinished = (status: EnquiryStatus): boolean => [EnquiryStatus.Enrolled, EnquiryStatus.Rejected, EnquiryStatus.Closed].includes(status);
