import {afterEach, beforeEach, describe, expect, it, vi} from 'vitest';
import {deleteAdminUser} from './api';

describe('admin api', () => {
  beforeEach(() => {
    vi.stubEnv('NEXT_PUBLIC_API_BASE_URL', 'http://api.test');
    vi.stubGlobal(
      'fetch',
      vi.fn(async () => new Response(null, {status: 204}))
    );
  });

  afterEach(() => {
    vi.unstubAllEnvs();
    vi.unstubAllGlobals();
  });

  it('sends an authenticated-client DELETE request for the selected account', async () => {
    const userId = '11111111-1111-4111-8111-111111111111';

    await expect(deleteAdminUser(userId)).resolves.toBeUndefined();

    const [input, init] = (fetch as unknown as {
      mock: {calls: [string | URL | Request, RequestInit][]};
    }).mock.calls[0]!;
    const url = typeof input === 'string'
      ? input
      : input instanceof URL
        ? input.toString()
        : input.url;

    expect(url).toBe(`http://api.test/api/admin/users/${userId}`);
    expect(init.method).toBe('DELETE');
  });
});
