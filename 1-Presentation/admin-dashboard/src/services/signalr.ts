import { HubConnectionBuilder, HubConnection, LogLevel } from '@microsoft/signalr';
import { LocationUpdate, NotificationMessage } from '@/types';
import { apiService } from './api';
import {
  DRIVER_STATUS_CHANGED_EVENT,
  JOB_STATUS_SUMMARY_UPDATED_EVENT,
  JOB_STATUS_UPDATED_EVENT,
  JOIN_JOB_TRACKING_METHOD,
  LEAVE_JOB_TRACKING_METHOD,
} from './signalr-events';

const SIGNALR_URL = resolveSignalRUrl();

function resolveSignalRUrl(): string {
  const configured = (process.env.NEXT_PUBLIC_SIGNALR_URL || 'https://localhost:5001/realtime').trim();
  if (configured.endsWith('/realtime')) {
    return configured;
  }

  return `${configured.replace(/\/$/, '')}/realtime`;
}

export class SignalRService {
  private connection: HubConnection | null = null;
  private isConnected = false;
  private readonly connectedCallbacks = new Set<() => void>();
  private readonly driverStatusChangedCallbacks = new Set<(driverId: number, status: number) => void>();
  private readonly jobStatusSummaryUpdatedCallbacks = new Set<(summary: unknown) => void>();
  private readonly jobStatusUpdatedCallbacks = new Set<(jobId: string, status: number) => void>();
  private readonly locationUpdateCallbacks = new Set<(update: LocationUpdate) => void>();
  private readonly notificationCallbacks = new Set<(notification: NotificationMessage) => void>();
  private readonly reconnectedCallbacks = new Set<() => void>();

  async connect(): Promise<void> {
    if (this.connection) {
      return;
    }

    const connection = new HubConnectionBuilder()
      // The hub refuses anonymous connections. The client sends this token as the Authorization header on
      // negotiate and as the access_token query value on the WebSocket, which cannot set headers.
      .withUrl(SIGNALR_URL, { accessTokenFactory: async () => (await apiService.getAuthToken()) ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Information)
      .build();
    connection.on('LocationUpdate', (update: LocationUpdate) => {
      this.locationUpdateCallbacks.forEach(callback => callback(update));
    });
    connection.on('Notification', (notification: NotificationMessage) => {
      this.notificationCallbacks.forEach(callback => callback(notification));
    });
    connection.on(JOB_STATUS_UPDATED_EVENT, (jobId: string, status: number) => {
      this.jobStatusUpdatedCallbacks.forEach(callback => callback(jobId, status));
    });
    connection.on(JOB_STATUS_SUMMARY_UPDATED_EVENT, (summary: unknown) => {
      this.jobStatusSummaryUpdatedCallbacks.forEach(callback => callback(summary));
    });
    connection.on(DRIVER_STATUS_CHANGED_EVENT, (driverId: number, status: number) => {
      this.driverStatusChangedCallbacks.forEach(callback => callback(driverId, status));
    });
    connection.onreconnecting(() => {
      if (this.connection === connection) {
        this.isConnected = false;
      }
    });
    connection.onreconnected(() => {
      if (this.connection !== connection) {
        return;
      }

      this.isConnected = true;
      this.reconnectedCallbacks.forEach(callback => callback());
    });
    connection.onclose(() => {
      if (this.connection === connection) {
        this.isConnected = false;
      }
    });
    this.connection = connection;

    try {
      await connection.start();
    } catch (error) {
      // A connection that disconnect() replaced or removed while it was starting is not a failure
      if (this.connection === connection) {
        this.connection = null;
      }
      throw error;
    }

    if (this.connection === connection) {
      this.isConnected = true;
      this.connectedCallbacks.forEach(callback => callback());
    }
  }

  async disconnect(): Promise<void> {
    const connection = this.connection;
    if (!connection) {
      return;
    }

    // Drop the reference before awaiting, so a connect() that follows straight away (React
    // StrictMode mounts, unmounts and mounts again) builds a new connection instead of
    // returning early and then losing it when this stop completes.
    this.connection = null;
    this.isConnected = false;
    await connection.stop();
  }

  // Location tracking methods
  onLocationUpdate(callback: (update: LocationUpdate) => void): void {
    this.locationUpdateCallbacks.add(callback);
  }

  offLocationUpdate(callback: (update: LocationUpdate) => void): void {
    this.locationUpdateCallbacks.delete(callback);
  }

  // Job status updates; the server sends the job id and the new status as its number
  onJobStatusUpdated(callback: (jobId: string, status: number) => void): void {
    this.jobStatusUpdatedCallbacks.add(callback);
  }

  offJobStatusUpdated(callback: (jobId: string, status: number) => void): void {
    this.jobStatusUpdatedCallbacks.delete(callback);
  }

  onJobStatusSummaryUpdated(callback: (summary: unknown) => void): void {
    this.jobStatusSummaryUpdatedCallbacks.add(callback);
  }

  offJobStatusSummaryUpdated(callback: (summary: unknown) => void): void {
    this.jobStatusSummaryUpdatedCallbacks.delete(callback);
  }

  onConnected(callback: () => void): void {
    this.connectedCallbacks.add(callback);
    if (this.isConnected) {
      callback();
    }
  }

  offConnected(callback: () => void): void {
    this.connectedCallbacks.delete(callback);
  }

  onReconnected(callback: () => void): void {
    this.reconnectedCallbacks.add(callback);
  }

  offReconnected(callback: () => void): void {
    this.reconnectedCallbacks.delete(callback);
  }

  // Notifications
  onNotification(callback: (notification: NotificationMessage) => void): void {
    this.notificationCallbacks.add(callback);
  }

  offNotification(callback: (notification: NotificationMessage) => void): void {
    this.notificationCallbacks.delete(callback);
  }

  // Driver status changes; the server sends the driver id and the new status as its number
  onDriverStatusChanged(callback: (driverId: number, status: number) => void): void {
    this.driverStatusChangedCallbacks.add(callback);
  }

  offDriverStatusChanged(callback: (driverId: number, status: number) => void): void {
    this.driverStatusChangedCallbacks.delete(callback);
  }

  // Join/Leave the group of one job, to receive that job's events
  async joinJobTracking(jobId: string): Promise<void> {
    if (this.connection && this.isConnected) {
      await this.connection.invoke(JOIN_JOB_TRACKING_METHOD, jobId);
    }
  }

  async leaveJobTracking(jobId: string): Promise<void> {
    if (this.connection && this.isConnected) {
      await this.connection.invoke(LEAVE_JOB_TRACKING_METHOD, jobId);
    }
  }

  get isConnectionActive(): boolean {
    return this.isConnected;
  }
}

export const signalRService = new SignalRService();