import { TestBed } from '@angular/core/testing';
import { HttpTransportType } from '@microsoft/signalr';
import { HUB_CONNECTION_FACTORY, SignalRProbe } from './signalr-probe.service';

type Behaviour = 'ok' | 'start fails' | 'ping fails' | 'stop fails' | 'create fails';

describe('SignalRProbe', () => {
  let attempted: HttpTransportType[];
  let calls: string[];

  function probeWith(behaviours: Partial<Record<HttpTransportType, Behaviour>>) {
    TestBed.configureTestingModule({
      providers: [
        {
          provide: HUB_CONNECTION_FACTORY,
          useValue: (transport: HttpTransportType) => {
            const behaviour = behaviours[transport] ?? 'start fails';
            attempted.push(transport);
            if (behaviour === 'create fails') throw new Error('bad url');
            return {
              start: async () => {
                if (behaviour === 'start fails' || behaviour === 'stop fails') {
                  throw new Error('cannot connect');
                }
              },
              invoke: async (method: string) => {
                calls.push(method);
                if (behaviour === 'ping fails') throw new Error('invoke failed');
                return '2026-01-01T00:00:00Z';
              },
              stop: async () => {
                calls.push('stop');
                if (behaviour === 'stop fails') throw new Error('stop failed');
              },
            };
          },
        },
      ],
    });
    return TestBed.inject(SignalRProbe).probe();
  }

  beforeEach(() => {
    attempted = [];
    calls = [];
  });

  it('returns WebSockets when it connects and pings, then closes the connection', async () => {
    const transport = await probeWith({ [HttpTransportType.WebSockets]: 'ok' });

    expect(transport).toBe('WebSockets');
    expect(attempted).toEqual([HttpTransportType.WebSockets]);
    expect(calls).toEqual(['Ping', 'stop']);
  });

  it('falls back to ServerSentEvents when WebSockets cannot connect', async () => {
    const transport = await probeWith({ [HttpTransportType.ServerSentEvents]: 'ok' });

    expect(transport).toBe('ServerSentEvents');
    expect(attempted).toEqual([HttpTransportType.WebSockets, HttpTransportType.ServerSentEvents]);
  });

  it('skips a transport that connects but cannot invoke Ping', async () => {
    const transport = await probeWith({
      [HttpTransportType.WebSockets]: 'ping fails',
      [HttpTransportType.ServerSentEvents]: 'ping fails',
      [HttpTransportType.LongPolling]: 'ok',
    });

    expect(transport).toBe('LongPolling');
  });

  it('tries the next transport when stopping a failed connection throws', async () => {
    const transport = await probeWith({
      [HttpTransportType.WebSockets]: 'stop fails',
      [HttpTransportType.ServerSentEvents]: 'ok',
    });

    expect(transport).toBe('ServerSentEvents');
  });

  it('tries the next transport when creating the connection throws', async () => {
    const transport = await probeWith({
      [HttpTransportType.WebSockets]: 'create fails',
      [HttpTransportType.ServerSentEvents]: 'ok',
    });

    expect(transport).toBe('ServerSentEvents');
  });

  it('returns none when no transport works', async () => {
    const transport = await probeWith({});

    expect(transport).toBe('none');
    expect(attempted).toEqual([
      HttpTransportType.WebSockets,
      HttpTransportType.ServerSentEvents,
      HttpTransportType.LongPolling,
    ]);
    expect(calls).toEqual(['stop', 'stop', 'stop']);
  });
});
