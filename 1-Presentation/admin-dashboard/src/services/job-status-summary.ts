import { z } from 'zod';

const count = z.number().int().nonnegative();

export const jobStatusSummarySchema = z.strictObject({
  pending: count,
  assigned: count,
  enRoute: count,
  received: count,
});

export type JobStatusSummary = z.infer<typeof jobStatusSummarySchema>;
