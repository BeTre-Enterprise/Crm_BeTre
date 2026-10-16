import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { AuthService } from '@core/auth/auth.service';
import { ToastService } from '@core/services/toast.service';

import { EntityNotesService } from '@shared/entity-context/services/entity-notes.service';
import { EntityNotesPanel } from '@shared/entity-context/components/entity-notes-panel/entity-notes-panel';
import { authStub } from '@testing/auth-stub';

describe('EntityNotesPanel', () => {
  let fixture: ComponentFixture<EntityNotesPanel>;
  let service: { list: ReturnType<typeof vi.fn>; create: ReturnType<typeof vi.fn> };

  async function setup(canWrite = true): Promise<void> {
    service = {
      list: vi.fn().mockReturnValue(of({ total: 0, items: [] })),
      create: vi.fn().mockReturnValue(
        of({
          id: 'n1',
          text: 'Contexto comercial relevante',
          createdAt: '2026-05-12T10:00:00Z',
        }),
      ),
    };

    await TestBed.configureTestingModule({
      imports: [EntityNotesPanel],
      providers: [
        { provide: EntityNotesService, useValue: service },
        {
          provide: AuthService,
          useValue: authStub({ capabilities: canWrite ? ['notes.read', 'notes.write'] : ['notes.read'] }),
        },
        { provide: ToastService, useValue: { success: vi.fn(), error: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(EntityNotesPanel);
    fixture.componentRef.setInput('context', { entityType: 'Contact', entityId: 'contact-1' });
    fixture.detectChanges();
  }

  afterEach(() => TestBed.resetTestingModule());

  it('should load notes and create a new note', async () => {
    await setup();

    const instance = fixture.componentInstance as unknown as {
      noteText: { setValue(value: string): void };
      createNote(): void;
    };
    instance.noteText.setValue('Contexto comercial relevante');
    instance.createNote();
    fixture.detectChanges();

    expect(service.list).toHaveBeenCalled();
    expect(service.create).toHaveBeenCalledWith(
      { entityType: 'Contact', entityId: 'contact-1' },
      'Contexto comercial relevante',
    );
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Contexto comercial relevante',
    );
  });

  it('should hide composer for Leitura users', async () => {
    await setup(false);

    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Adicionar nota');
  });
});
