export interface JobStatusSummary {
  pending: number;
  assigned: number;
  enRoute: number;
  received: number;
}

export function parseJobStatusSummary(payload: unknown): JobStatusSummary | undefined {
  if (!payload || typeof payload !== 'object' || Array.isArray(payload)) return undefined;

  const { pending, assigned, enRoute, received } = payload as Record<string, unknown>;
  const isCount = (value: unknown): value is number =>
    typeof value === 'number' && Number.isSafeInteger(value) && value >= 0;

  if (isCount(pending) && isCount(assigned) && isCount(enRoute) && isCount(received)) {
    return { pending, assigned, enRoute, received };
  }
}
