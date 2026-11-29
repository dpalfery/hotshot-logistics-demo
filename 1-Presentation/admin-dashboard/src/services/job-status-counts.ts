export interface JobStatusCounts {
  pending: number;
  assigned: number;
  enRoute: number;
  received: number;
}

export function parseJobStatusCounts(value: unknown, source: 'http' | 'signalr'): JobStatusCounts {
  const invalid = () => new Error(`Invalid job status counts from ${source}`);
  if (typeof value !== 'object' || value === null || Array.isArray(value) || Object.keys(value).length !== 4) {
    throw invalid();
  }

  const read = (key: keyof JobStatusCounts) => {
    const raw: unknown = Reflect.get(value, key);
    const count = source === 'http' && typeof raw === 'string' && /^[0-9]{10}$/.test(raw)
      ? Number(raw)
      : source === 'signalr' ? raw : undefined;
    if (typeof count !== 'number' || !Number.isInteger(count) || count < 0 || count > 2147483647) {
      throw invalid();
    }
    return count;
  };

  return { pending: read('pending'), assigned: read('assigned'), enRoute: read('enRoute'), received: read('received') };
}
