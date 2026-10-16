import type { APIRequestContext } from '@playwright/test';
import { expect } from '@playwright/test';

import type { E2EConfig } from './e2e-env';
import { uniqueName } from './e2e-env';
import { readStoredSession, SESSION_MAX_AGE_MS, writeStoredSession } from './session-file';

type JsonObject = Record<string, unknown>;

interface LoginResponse {
  accessToken?: string;
  user?: {
    id?: string;
    name?: string;
    email?: string;
    roles?: string[];
  };
}

interface PagedResult<T> {
  items?: T[];
  total?: number;
}

interface StageDto {
  id: string;
  name: string;
  sortOrder: number;
  isActive: boolean;
}

interface CompanyDto {
  id: string;
  name?: string;
}

interface ContactDto {
  id: string;
  name?: string;
  email?: string;
}

interface LeadDto {
  id: string;
  name?: string;
  status?: string;
}

interface OpportunityDto {
  id: string;
  title?: string;
  status?: string;
  stageId?: string | null;
}

interface ActivityDto {
  id: string;
  subject?: string;
  status?: string;
}

interface ProposalDto {
  id: string;
  status?: string;
  opportunityId?: string;
}

interface UserDto {
  id: string;
  name?: string;
  email?: string;
  roles?: string[];
}

interface LaborRoleDto {
  id: string;
  name?: string;
}

interface EstimateDto {
  id: string;
  status?: string;
}

interface CachedSession {
  readonly body: LoginResponse;
  readonly token: string;
  readonly userId: string;
  readonly obtainedAt: number;
}

const sessionCache = new Map<string, CachedSession>();

export function resetE2ESessionCache(): void {
  sessionCache.clear();
}

export class E2EApiClient {
  private token = '';
  private userId = '';

  constructor(
    private readonly request: APIRequestContext,
    private readonly config: E2EConfig,
  ) {}

  get accessToken(): string {
    return this.token;
  }

  get currentUserId(): string {
    return this.userId;
  }

  async login(): Promise<LoginResponse> {
    const cached = sessionCache.get(this.config.email);
    if (cached && Date.now() - cached.obtainedAt < SESSION_MAX_AGE_MS) {
      this.token = cached.token;
      this.userId = cached.userId;
      return cached.body;
    }

    const stored = readStoredSession();
    if (stored) {
      this.token = stored.accessToken;
      this.userId = stored.userId;
      const body: LoginResponse = { accessToken: stored.accessToken, user: stored.user };
      sessionCache.set(this.config.email, {
        body,
        token: this.token,
        userId: this.userId,
        obtainedAt: stored.obtainedAt,
      });
      return body;
    }

    const response = await this.request.post(this.url('/api/v1/auth/login'), {
      data: { email: this.config.email, password: this.config.password },
    });
    await expect(response, await response.text()).toBeOK();
    const body = (await response.json()) as LoginResponse;
    if (!body.accessToken) {
      throw new Error('Login response did not include accessToken.');
    }
    this.token = body.accessToken;
    this.userId = body.user?.id ?? '';
    const obtainedAt = Date.now();
    sessionCache.set(this.config.email, {
      body,
      token: this.token,
      userId: this.userId,
      obtainedAt,
    });
    writeStoredSession({
      accessToken: this.token,
      userId: this.userId,
      user: body.user as Record<string, unknown> | undefined,
      obtainedAt,
    });
    return body;
  }

  async ensureAuthenticated(): Promise<void> {
    if (!this.token) {
      await this.login();
    }
  }

  async ensureStages(count = 2): Promise<StageDto[]> {
    await this.ensureAuthenticated();
    let stages = await this.getJson<StageDto[]>('/api/v1/opportunity-stages');
    let active = stages.filter((stage) => stage.isActive).sort(byStageOrder);

    while (active.length < count) {
      const nextOrder = Math.max(0, ...stages.map((stage) => stage.sortOrder ?? 0)) + 10;
      const created = await this.postJson<StageDto>('/api/v1/opportunity-stages', {
        name: uniqueName('E2E Stage'),
        sortOrder: nextOrder,
        isActive: true,
      });
      stages = [...stages, created];
      active = stages.filter((stage) => stage.isActive).sort(byStageOrder);
    }

    return active;
  }

  async createCompany(name = uniqueName('E2E Company')): Promise<CompanyDto> {
    await this.ensureAuthenticated();
    return this.postJson<CompanyDto>('/api/v1/companies', {
      name,
      tradeName: `${name} Trade`,
      website: 'https://example.com',
      industry: 'Software',
      sizeRange: '11-50',
      notes: 'Criada por teste E2E.',
    });
  }

  async createContact(companyId: string, name = uniqueName('E2E Contact')): Promise<ContactDto> {
    await this.ensureAuthenticated();
    return this.postJson<ContactDto>('/api/v1/contacts', {
      companyId,
      name,
      email: `${slug(name)}@example.com`,
      phone: '+5511999999999',
      whatsApp: '+5511999999999',
      title: 'Sponsor',
      isPrimary: true,
      notes: 'Criado por teste E2E.',
    });
  }

  async createAdminLead(name = uniqueName('E2E Lead')): Promise<LeadDto> {
    await this.ensureAuthenticated();
    return this.postJson<LeadDto>('/api/v1/admin/leads', {
      name,
      email: `${slug(name)}@example.com`,
      phone: '+5511888888888',
      company: `${name} Company`,
      service: 'Software sob medida',
      subject: 'Teste E2E',
      message: 'Lead criado por teste E2E para validacao de qualificacao.',
      source: 'e2e',
      consentAccepted: true,
      consentVersion: 'e2e',
      lang: 'pt-BR',
      pagePath: '/e2e',
    });
  }

  async findOpportunityByTitle(title: string): Promise<OpportunityDto | null> {
    await this.ensureAuthenticated();
    const params = new URLSearchParams({
      page: '1',
      pageSize: '20',
      query: title,
    });
    const page = await this.getJson<PagedResult<OpportunityDto>>(
      `/api/v1/opportunities?${params.toString()}`,
    );
    return page.items?.find((item) => item.title === title) ?? null;
  }

  async createOpportunity(params: {
    companyId: string;
    contactId?: string;
    stageId: string;
    title?: string;
  }): Promise<OpportunityDto> {
    await this.ensureAuthenticated();
    return this.postJson<OpportunityDto>('/api/v1/opportunities', {
      companyId: params.companyId,
      primaryContactId: params.contactId,
      stageId: params.stageId,
      title: params.title ?? uniqueName('E2E Opportunity'),
      expectedValue: 15000,
      probability: 0.35,
      expectedCloseDate: futureDate(30),
    });
  }

  async moveOpportunity(id: string, stageId: string): Promise<OpportunityDto> {
    await this.ensureAuthenticated();
    return this.postJson<OpportunityDto>(`/api/v1/opportunities/${id}/move-stage`, {
      stageId,
      reason: 'Movimentacao E2E.',
    });
  }

  async createActivity(subject: string, companyId: string): Promise<ActivityDto> {
    await this.ensureAuthenticated();
    return this.postJson<ActivityDto>('/api/v1/activities', {
      type: 'Task',
      subject,
      body: 'Atividade criada por teste E2E.',
      dueAt: new Date().toISOString(),
      companyId,
      ownerUserId: this.currentUserId,
    });
  }

  async getActivity(id: string): Promise<ActivityDto> {
    await this.ensureAuthenticated();
    return this.getJson<ActivityDto>(`/api/v1/activities/${id}`);
  }

  async createLaborRole(name = uniqueName('E2E Role')): Promise<LaborRoleDto> {
    await this.ensureAuthenticated();
    return this.postJson<LaborRoleDto>('/api/v1/labor-roles', {
      name,
      level: 'Senior',
      description: 'Papel criado por teste E2E.',
    });
  }

  async createRate(laborRoleId: string): Promise<void> {
    await this.ensureAuthenticated();
    await this.postNoContent('/api/v1/rate-card', {
      laborRoleId,
      hourlyRate: 180,
      currency: 'BRL',
      validFrom: pastDate(1),
      validTo: null,
      notes: 'Rate criado por teste E2E.',
    });
  }

  async createEstimate(opportunityId: string, laborRoleId: string): Promise<EstimateDto> {
    await this.ensureAuthenticated();
    return this.postJson<EstimateDto>(`/api/v1/opportunities/${opportunityId}/estimates`, {
      notes: 'Estimate criada por teste E2E.',
      lines: [{ laborRoleId, description: 'Implementacao E2E', hours: 12 }],
      assumptions: ['Ambiente de homologacao disponivel.'],
      outOfScope: ['Deploy produtivo.'],
      currency: 'BRL',
      markupPercent: 0.25,
      discountAmount: 0,
      adjustmentAmount: 0,
    });
  }

  async createProposal(
    opportunityId: string,
    sections?: {
      title: string;
      content: string;
      type: 'RichText';
      sortOrder: number;
      isActive: boolean;
    }[],
  ): Promise<ProposalDto> {
    await this.ensureAuthenticated();
    return this.postJson<ProposalDto>(`/api/v1/opportunities/${opportunityId}/proposals`, {
      validUntil: futureDate(15),
      notes: 'Proposal criada por teste E2E.',
      items: [
        {
          title: 'Pacote comercial E2E',
          description: 'Item de proposta criado pelo Playwright.',
          quantity: 1,
          unitPrice: 12000,
        },
      ],
      currency: 'BRL',
      markupPercent: 0.2,
      discountAmount: 0,
      adjustmentAmount: 0,
      sections,
    });
  }

  async createDisposableUser(): Promise<UserDto> {
    await this.ensureAuthenticated();
    const suffix = Date.now();

    return this.postJson<UserDto>('/api/v1/users', {
      name: `E2E Disposable ${suffix}`,
      email: `e2e.disposable.${suffix}@example.com`,
      roles: ['Leitura'],
    });
  }

  async deleteUser(id: string): Promise<void> {
    await this.ensureAuthenticated();
    const response = await this.request.delete(this.url(`/api/v1/users/${id}`), {
      headers: this.authHeaders(),
    });
    if (response.status() !== 404) {
      await expect(response, await response.text()).toBeOK();
    }
  }

  async getOpportunity(id: string): Promise<OpportunityDto> {
    await this.ensureAuthenticated();
    return this.getJson<OpportunityDto>(`/api/v1/opportunities/${id}`);
  }

  private async getJson<T>(path: string): Promise<T> {
    const response = await this.request.get(this.url(path), { headers: this.authHeaders() });
    await expect(response, await response.text()).toBeOK();
    return (await response.json()) as T;
  }

  private async postJson<T>(path: string, data: JsonObject): Promise<T> {
    const response = await this.request.post(this.url(path), {
      headers: this.authHeaders(),
      data,
    });
    await expect(response, await response.text()).toBeOK();
    return (await response.json()) as T;
  }

  private async postNoContent(path: string, data: JsonObject): Promise<void> {
    const response = await this.request.post(this.url(path), {
      headers: this.authHeaders(),
      data,
    });
    await expect(response, await response.text()).toBeOK();
  }

  private authHeaders(): Record<string, string> {
    return {
      Authorization: `Bearer ${this.token}`,
    };
  }

  private url(path: string): string {
    return `${this.config.apiUrl}${path}`;
  }
}

function byStageOrder(left: StageDto, right: StageDto): number {
  return left.sortOrder - right.sortOrder || left.name.localeCompare(right.name);
}

function slug(value: string): string {
  return value
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '.')
    .replace(/(^\.|\.$)/g, '');
}

function futureDate(days: number): string {
  const date = new Date();
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}

function pastDate(days: number): string {
  const date = new Date();
  date.setUTCDate(date.getUTCDate() - days);
  return date.toISOString().slice(0, 10);
}
