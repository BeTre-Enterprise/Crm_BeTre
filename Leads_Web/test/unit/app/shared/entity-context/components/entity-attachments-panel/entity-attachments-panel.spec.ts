import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { EntityAttachmentsService } from '@shared/entity-context/services/entity-attachments.service';
import { EntityAttachmentsPanel } from '@shared/entity-context/components/entity-attachments-panel/entity-attachments-panel';
import { authStub } from '@testing/auth-stub';

describe('EntityAttachmentsPanel', () => {
  let fixture: ComponentFixture<EntityAttachmentsPanel>;
  let service: {
    policy: ReturnType<typeof vi.fn>;
    list: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    upload: ReturnType<typeof vi.fn>;
    download: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    service = {
      policy: vi.fn().mockReturnValue(
        of({
          maxFileSizeBytes: 10 * 1024 * 1024,
          allowedExtensions: ['.pdf', '.png'],
          allowedContentTypes: ['application/pdf', 'image/png'],
        }),
      ),
      list: vi.fn().mockReturnValue(of({ total: 0, items: [] })),
      create: vi.fn().mockReturnValue(
        of({
          id: 'a1',
          fileName: 'briefing.pdf',
          contentType: 'application/pdf',
          sizeBytes: 1200,
          createdAt: '2026-05-12T10:00:00Z',
        }),
      ),
      upload: vi.fn().mockReturnValue(
        of({
          id: 'a2',
          fileName: 'proposta.pdf',
          contentType: 'application/pdf',
          sizeBytes: 2200,
          hasContent: true,
          createdAt: '2026-05-12T11:00:00Z',
        }),
      ),
      download: vi.fn().mockReturnValue(of(new Blob())),
    };

    await TestBed.configureTestingModule({
      imports: [EntityAttachmentsPanel],
      providers: [
        { provide: EntityAttachmentsService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({
            capabilities: ['attachments.read', 'attachments.write', 'attachments.download'],
          }),
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EntityAttachmentsPanel);
    fixture.componentRef.setInput('context', { entityType: 'Opportunity', entityId: 'opp-1' });
    fixture.detectChanges();
  });

  it('should load attachments and create metadata', () => {
    const instance = fixture.componentInstance as unknown as {
      form: {
        setValue(value: {
          fileName: string;
          contentType: string;
          sizeBytes: number;
          externalReference: string;
          notes: string;
        }): void;
      };
      createAttachment(): void;
    };
    instance.form.setValue({
      fileName: 'briefing.pdf',
      contentType: 'application/pdf',
      sizeBytes: 1200,
      externalReference: '',
      notes: 'Briefing comercial',
    });
    instance.createAttachment();
    fixture.detectChanges();

    expect(service.create).toHaveBeenCalledWith(
      { entityType: 'Opportunity', entityId: 'opp-1' },
      expect.objectContaining({ fileName: 'briefing.pdf', contentType: 'application/pdf' }),
    );




    expect(service.create).not.toHaveBeenCalledWith(
      expect.anything(),
      expect.objectContaining({ storageKey: expect.anything() }),
    );
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('briefing.pdf');
  });

  it('should register an external reference without technical metadata inputs', () => {
    const instance = fixture.componentInstance as unknown as {
      form: {
        patchValue(value: Record<string, unknown>): void;
      };
      createAttachment(): void;
    };

    instance.form.patchValue({
      fileName: 'Proposta assinada.pdf',
      externalReference: 'https://docs.example/proposta',
    });
    instance.createAttachment();

    expect(service.create).toHaveBeenCalledWith(
      { entityType: 'Opportunity', entityId: 'opp-1' },
      expect.objectContaining({
        fileName: 'Proposta assinada.pdf',
        contentType: 'application/octet-stream',
        externalReference: 'https://docs.example/proposta',
      }),
    );
  });

  it('should upload the selected binary file for the current entity', () => {
    const instance = fixture.componentInstance as unknown as {
      selectFile(event: Event): void;
      createAttachment(): void;
    };
    const file = new File(['proposal'], 'proposta.pdf', { type: 'application/pdf' });

    instance.selectFile({ target: { files: [file] } } as unknown as Event);
    instance.createAttachment();

    expect(service.upload).toHaveBeenCalledWith(
      { entityType: 'Opportunity', entityId: 'opp-1' },
      file,
      expect.objectContaining({ externalReference: null, notes: null }),
    );
  });


  it('oferece ao seletor de arquivo só o que o servidor aceita', () => {
    const input = fixture.nativeElement.querySelector('input[type="file"]') as HTMLInputElement;

    expect(service.policy).toHaveBeenCalled();
    expect(input.getAttribute('accept')).toContain('.pdf');
    expect(input.getAttribute('accept')).toContain('application/pdf');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Até 10 MB');
  });



  it('recusa formato fora da política sem tentar o upload', () => {
    const instance = fixture.componentInstance as unknown as {
      selectFile(event: Event): void;
      fileError(): string;
      createAttachment(): void;
    };

    const file = new File(['<svg/>'], 'diagrama.svg', { type: 'image/svg+xml' });
    instance.selectFile({ target: { files: [file], value: 'x' } } as unknown as Event);
    fixture.detectChanges();

    expect(instance.fileError()).toContain('Formato não aceito');
    expect(instance.fileError()).toContain('.pdf');

    instance.createAttachment();
    expect(service.upload).not.toHaveBeenCalled();
  });

  it('recusa arquivo maior que o limite publicado', () => {
    const instance = fixture.componentInstance as unknown as {
      selectFile(event: Event): void;
      fileError(): string;
    };

    const big = new File([new Uint8Array(2)], 'grande.pdf', { type: 'application/pdf' });
    Object.defineProperty(big, 'size', { value: 11 * 1024 * 1024 });

    instance.selectFile({ target: { files: [big], value: 'x' } } as unknown as Event);

    expect(instance.fileError()).toContain('limite de 10 MB');
  });
});
