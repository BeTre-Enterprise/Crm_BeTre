import { TestBed } from '@angular/core/testing';

import { ToastService } from '@core/services/toast.service';

describe('ToastService', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should add and dismiss toast messages', () => {
    TestBed.configureTestingModule({});
    const service = TestBed.inject(ToastService);

    service.success('Salvo', 'Operação concluída.');
    const toast = service.messages()[0];

    expect(service.hasMessages()).toBe(true);
    expect(toast.title).toBe('Salvo');

    service.dismiss(toast.id);

    expect(service.hasMessages()).toBe(false);
  });

  it('should let a feature message replace the generic HTTP error of the same failure', async () => {
    TestBed.configureTestingModule({});
    const service = TestBed.inject(ToastService);


    service.httpError('danger', 'Erro inesperado', 'Ocorreu um erro inesperado.');
    service.error('Merge não executado', 'Revise conflito, permissão ou estado.');

    expect(service.messages()).toHaveLength(1);
    expect(service.messages()[0].title).toBe('Merge não executado');
  });

  it('should keep the generic HTTP error when the feature says nothing', async () => {
    TestBed.configureTestingModule({});
    const service = TestBed.inject(ToastService);

    service.httpError('warning', 'Conflito de atualização', 'Registro alterado.');
    await Promise.resolve();

    expect(service.messages()).toHaveLength(1);
    expect(service.messages()[0].title).toBe('Conflito de atualização');
  });

  it('should not swallow a later unrelated message', async () => {
    TestBed.configureTestingModule({});
    const service = TestBed.inject(ToastService);

    service.httpError('danger', 'Erro interno', 'Falha ao salvar.');

    await Promise.resolve();
    service.success('Salvo', 'Outro registro foi salvo.');

    expect(service.messages().map((toast) => toast.title)).toEqual(['Erro interno', 'Salvo']);
  });

  it('should auto dismiss toast messages', () => {
    TestBed.configureTestingModule({});
    const service = TestBed.inject(ToastService);

    service.info('Aviso', 'Mensagem operacional.');
    vi.advanceTimersByTime(6000);

    expect(service.hasMessages()).toBe(false);
  });
});
