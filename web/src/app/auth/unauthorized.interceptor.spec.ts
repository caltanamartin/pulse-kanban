import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { SessionService } from './session.service';
import { unauthorizedInterceptor } from './unauthorized.interceptor';

describe('unauthorizedInterceptor', () => {
  let client: HttpClient;
  let http: HttpTestingController;
  let markSignedOut: ReturnType<typeof vi.fn>;
  let navigate: ReturnType<typeof vi.fn>;
  let failures: number[];

  beforeEach(() => {
    markSignedOut = vi.fn();
    failures = [];
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([unauthorizedInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: SessionService, useValue: { markSignedOut } },
      ],
    });
    client = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
    navigate = vi.fn().mockResolvedValue(true);
    TestBed.inject(Router).navigateByUrl = navigate as Router['navigateByUrl'];
  });

  afterEach(() => http.verify());

  function fail(url: string, status: number) {
    client.get(url).subscribe({ error: (error) => failures.push(error.status) });
    http.expectOne(url).flush(null, { status, statusText: 'x' });
  }

  it('401_on_other_api_calls_signs_out_and_navigates', () => {
    fail('/api/boards', 401);

    expect(markSignedOut).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledWith('/login');
    expect(failures).toEqual([401]);
  });

  it('401_on_api_me_is_left_to_the_session_service', () => {
    fail('/api/me', 401);

    expect(markSignedOut).not.toHaveBeenCalled();
    expect(navigate).not.toHaveBeenCalled();
    expect(failures).toEqual([401]);
  });

  it('ignores other errors', () => {
    fail('/api/boards', 500);

    expect(markSignedOut).not.toHaveBeenCalled();
    expect(navigate).not.toHaveBeenCalled();
    expect(failures).toEqual([500]);
  });
});
