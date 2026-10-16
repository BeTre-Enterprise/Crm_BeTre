import { environment } from '../../../../environments/environment';
import { ApiConfiguration } from '../generated/api-configuration';

export function configureApiRootUrl(configuration: ApiConfiguration): void {
  configuration.rootUrl = environment.apiBaseUrl;
}
