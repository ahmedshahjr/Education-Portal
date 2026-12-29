/** A yyyy-MM-dd value as a local date, which the generated client writes back as the same calendar day. */
export const localDate = (key: string): Date => {
  const [year = 0, month = 1, day = 1] = key.split('-').map(Number);
  return new Date(year, month - 1, day);
};
