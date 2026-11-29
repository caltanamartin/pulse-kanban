import { inject, Injectable, InjectionToken } from '@angular/core';
import {
  HttpTransportType,
  HubConnection,
  HubConnectionBuilder,
  LogLevel,
} from '@microsoft/signalr';

export type SignalRTransport = 'WebSockets' | 'ServerSentEvents' | 'LongPolling' | 'none';

type ProbeConnection = Pick<HubConnection, 'start' | 'invoke' | 'stop'>;

export const HUB_CONNECTION_FACTORY = new InjectionToken<
  (transport: HttpTransportType) => ProbeConnection
>('HUB_CONNECTION_FACTORY', {
  providedIn: 'root',
  factory: () => (transport) =>
    new HubConnectionBuilder()
      .withUrl('/hubs/health', { transport })
      .configureLogging(LogLevel.Warning)
      .build(),
});

// Best transport first.
const TRANSPORTS = [
  ['WebSockets', HttpTransportType.WebSockets],
  ['ServerSentEvents', HttpTransportType.ServerSentEvents],
  ['LongPolling', HttpTransportType.LongPolling],
] as const;

@Injectable({ providedIn: 'root' })
export class SignalRProbe {
  private readonly createConnection = inject(HUB_CONNECTION_FACTORY);

  /** Returns the first transport that connects to the health hub and completes a `Ping`. */
  async probe(): Promise<SignalRTransport> {
    for (const [name, transport] of TRANSPORTS) {
      let connection: ProbeConnection | undefined;
      try {
        connection = this.createConnection(transport);
        await connection.start();
        await connection.invoke('Ping');
        return name;
      } catch {
        // This transport does not get through; try the next one.
      } finally {
        // A failing stop must not abort the probe.
        await connection?.stop().catch(() => undefined);
      }
    }
    return 'none';
  }
}
