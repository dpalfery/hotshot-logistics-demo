import { z } from 'zod';

export const jobStatusSummarySchema = z.strictObject({
  pending: z.int().nonnegative(),
  assigned: z.int().nonnegative(),
  enRoute: z.int().nonnegative(),
  received: z.int().nonnegative(),
});

export type JobStatusSummary = z.infer<typeof jobStatusSummarySchema>;
