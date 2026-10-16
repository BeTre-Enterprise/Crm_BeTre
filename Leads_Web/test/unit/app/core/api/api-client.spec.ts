import { ApiConfiguration, type LoginRequest } from '@core/api/generated/index';

describe('HTTP API client', () => {
  it('should expose generated models and configuration', () => {
    const configuration = new ApiConfiguration();
    const loginRequest: LoginRequest = {
      email: 'admin@betre.com.br',
      password: 'secret',
    };

    expect(configuration.rootUrl).toBeTruthy();
    expect(loginRequest.email).toContain('@');
  });
});
