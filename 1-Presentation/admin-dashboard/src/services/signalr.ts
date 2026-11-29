import { HubConnectionBuilder, HubConnection, LogLevel } from '@microsoft/signalr';
import { JobStatusCountsSnapshot, LocationUpdate, NotificationMessage } from '@/types';
import { apiService, decodeJobStatusCountsSnapshot } from './api';
import {
  DRIVER_STATUS_CHANGED_EVENT,
  GET_JOB_STATUS_COUNTS_METHOD,
  JOB_STATUS_COUNTS_UPDATED_EVENT,
  JOB_STATUS_UPDATED_EVENT,
  JOIN_JOB_TRACKING_METHOD,
  LEAVE_JOB_TRACKING_METHOD,
} from './signalr-events';

const SIGNALR_URL = resolveSignalRUrl();

type ConnectionLifecycle =
  | { status: 'ready'; generation: number }
  | { status: 'lost'; generation: number };

function resolveSignalRUrl(): string {
  const configured = (process.env.NEXT_PUBLIC_SIGNALR_URL || 'https://localhost:5001/realtime').trim();
  return configured.endsWith('/realtime') ? configured : `${configured.replace(/\/$/, '')}/realtime`;
}

export class SignalRService {
  private connection: HubConnection | null = null;
  private startPromise: Promise<void> | null = null;
  private isConnected = false;
  private generation = 0;
  private lifecycleSubscribers = new Set<(event: ConnectionLifecycle) => void>();
  private summaryReads = new Map<number, Promise<JobStatusCountsSnapshot>>();

  async connect(): Promise<void> {
    if (this.isConnected && this.connection) return;
    if (this.startPromise) return this.startPromise;

    const connection = new HubConnectionBuilder()
      .withUrl(SIGNALR_URL, { accessTokenFactory: async () => (await apiService.getAuthToken()) ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Information)
      .build();
    const generation = ++this.generation;
    this.connection = connection;

    connection.onreconnecting(() => {
      if (this.connection !== connection) return;
      this.isConnected = false;
      this.notify({ status: 'lost', generation: this.generation });
    });
    connection.onreconnected(() => {
      if (this.connection !== connection) return;
      this.isConnected = true;
      this.generation += 1;
      this.refreshSummaryHandlers();
      this.notify({ status: 'ready', generation: this.generation });
    });
    connection.onclose(() => {
      if (this.connection !== connection) return;
      this.isConnected = false;
      this.generation += 1;
      this.summaryReads.clear();
      this.notify({ status: 'lost', generation: this.generation });
    });

    const attempt = connection.start()
      .then(() => {
        if (this.connection !== connection || this.generation !== generation) return;
        this.isConnected = true;
      })
      .catch(error => {
        if (this.connection === connection) {
          this.connection = null;
          this.isConnected = false;
        }
        throw error;
      })
      .finally(() => {
        if (this.startPromise === attempt) this.startPromise = null;
      });
    this.startPromise = attempt;
    return attempt;
  }

  async disconnect(): Promise<void> {
    const connection = this.connection;
    if (!connection) return;
    this.connection = null;
    this.startPromise = null;
    this.isConnected = false;
    this.generation += 1;
    this.summaryReads.clear();
    await connection.stop();
  }

  onConnectionLifecycle(callback: (event: ConnectionLifecycle) => void): () => void {
    this.lifecycleSubscribers.add(callback);
    return () => this.lifecycleSubscribers.delete(callback);
  }

  private notify(event: ConnectionLifecycle): void {
    this.lifecycleSubscribers.forEach(callback => callback(event));
  }

  getJobStatusCounts(): Promise<JobStatusCountsSnapshot> {
    const connection = this.connection;
    const generation = this.generation;
    if (!connection || !this.isConnected) {
      return Promise.reject(new Error('SignalR is not ready'));
    }
    const existing = this.summaryReads.get(generation);
    if (existing) return existing;
    const read = connection.invoke<unknown>(GET_JOB_STATUS_COUNTS_METHOD).then(decodeJobStatusCountsSnapshot);
    this.summaryReads.set(generation, read);
    void read.finally(() => {
      if (this.summaryReads.get(generation) === read && !this.isGenerationReady(generation)) {
        this.summaryReads.delete(generation);
      }
    }).catch(() => {});
    return read;
  }

  isGenerationReady(generation: number): boolean {
    return this.isConnected && this.connection !== null && this.generation === generation;
  }

  get connectionGeneration(): number {
    return this.generation;
  }

  onJobStatusCountsUpdated(
    callback: (snapshot: JobStatusCountsSnapshot) => void,
    onInvalid?: (error: unknown) => void
  ): void {
    const handlerGeneration = this.generation;
    const handler = this.createSummaryHandler(handlerGeneration, callback, onInvalid);
    this.summaryHandlers.set(callback, { handler, generation: handlerGeneration, callback, onInvalid });
    this.connection?.on(JOB_STATUS_COUNTS_UPDATED_EVENT, handler);
  }

  offJobStatusCountsUpdated(callback: (snapshot: JobStatusCountsSnapshot) => void): void {
    // SignalR handlers are wrapped at attach time, so retain subscriber identity explicitly.
    const entry = this.summaryHandlers.get(callback);
    if (entry) {
      this.connection?.off(JOB_STATUS_COUNTS_UPDATED_EVENT, entry.handler);
      this.summaryHandlers.delete(callback);
    }
  }

  private createSummaryHandler(
    generation: number,
    callback: (snapshot: JobStatusCountsSnapshot) => void,
    onInvalid?: (error: unknown) => void
  ): (value: unknown) => void {
    return (value: unknown) => {
      if (!this.isGenerationReady(generation)) return;
      try {
        callback(decodeJobStatusCountsSnapshot(value));
      } catch (error) {
        onInvalid?.(error);
      }
    };
  }

  private refreshSummaryHandlers(): void {
    for (const [callback, record] of this.summaryHandlers) {
      this.connection?.off(JOB_STATUS_COUNTS_UPDATED_EVENT, record.handler);
      const handler = this.createSummaryHandler(this.generation, record.callback, record.onInvalid);
      this.summaryHandlers.set(callback, { ...record, generation: this.generation, handler });
      this.connection?.on(JOB_STATUS_COUNTS_UPDATED_EVENT, handler);
    }
  }

  private summaryHandlers = new Map<
    (snapshot: JobStatusCountsSnapshot) => void,
    {
      handler: (value: unknown) => void;
      generation: number;
      callback: (snapshot: JobStatusCountsSnapshot) => void;
      onInvalid?: (error: unknown) => void;
    }
  >();

  onLocationUpdate(callback: (update: LocationUpdate) => void): void {
    this.connection?.on('LocationUpdate', callback);
  }
  offLocationUpdate(callback: (update: LocationUpdate) => void): void {
    this.connection?.off('LocationUpdate', callback);
  }
  onJobStatusUpdated(callback: (jobId: string, status: number) => void): void {
    this.connection?.on(JOB_STATUS_UPDATED_EVENT, callback);
  }
  offJobStatusUpdated(callback: (jobId: string, status: number) => void): void {
    this.connection?.off(JOB_STATUS_UPDATED_EVENT, callback);
  }
  onNotification(callback: (notification: NotificationMessage) => void): void {
    this.connection?.on('Notification', callback);
  }
  offNotification(callback: (notification: NotificationMessage) => void): void {
    this.connection?.off('Notification', callback);
  }
  onDriverStatusChanged(callback: (driverId: number, status: number) => void): void {
    this.connection?.on(DRIVER_STATUS_CHANGED_EVENT, callback);
  }
  offDriverStatusChanged(callback: (driverId: number, status: number) => void): void {
    this.connection?.off(DRIVER_STATUS_CHANGED_EVENT, callback);
  }
  async joinJobTracking(jobId: string): Promise<void> {
    if (this.connection && this.isConnected) await this.connection.invoke(JOIN_JOB_TRACKING_METHOD, jobId);
  }
  async leaveJobTracking(jobId: string): Promise<void> {
    if (this.connection && this.isConnected) await this.connection.invoke(LEAVE_JOB_TRACKING_METHOD, jobId);
  }
  get isConnectionActive(): boolean {
    return this.isConnected;
  }
}

export const signalRService = new SignalRService();
