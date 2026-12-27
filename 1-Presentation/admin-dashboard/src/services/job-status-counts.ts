import { z } from 'zod';

const count = z.number().int().nonnegative();
export const jobStatusCountsSchema = z.object({
  pending: count,
  assigned: count,
  enRoute: count,
  received: count,
});

export type JobStatusCounts = z.infer<typeof jobStatusCountsSchema>;
