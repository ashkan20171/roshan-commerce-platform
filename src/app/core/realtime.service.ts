import { Injectable, inject } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { AuthService } from './auth.service';

export interface LiveCustomerNotification { title: string; body: string; type: string; link?: string; }
export interface LiveAssistantMessage { conversationId: string; messageId: number; answer: string; engine: string; agent: string; createdAtUtc: string; }

@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;

  async connect(onAssistantMessage: (message: LiveAssistantMessage) => void, onNotification?: (notification: LiveCustomerNotification) => void): Promise<boolean> {
    if (!this.auth.token) return false;
    if (this.connection?.state === 'Connected') return true;
    this.connection = new HubConnectionBuilder()
      .withUrl('/hubs/store', { accessTokenFactory: () => this.auth.token ?? '' })
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .configureLogging(LogLevel.Warning)
      .build();
    this.connection.on('assistant.message', onAssistantMessage);
    if (onNotification) this.connection.on('customer.notification', onNotification);
    try { await this.connection.start(); return true; } catch { /* HTTP remains the reliable fallback. */ return false; }
  }

  async disconnect(): Promise<void> {
    const current = this.connection;
    this.connection = null;
    if (current) { try { await current.stop(); } catch { /* Ignore disconnect failures. */ } }
  }
}
