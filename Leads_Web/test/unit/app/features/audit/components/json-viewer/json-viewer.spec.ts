import { ComponentFixture, TestBed } from '@angular/core/testing';

import { JsonViewer } from '@features/audit/components/json-viewer/json-viewer';

describe('JsonViewer', () => {
  let fixture: ComponentFixture<JsonViewer>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [JsonViewer],
    }).compileComponents();

    fixture = TestBed.createComponent(JsonViewer);
  });

  it('renders formatted metadata json', () => {
    fixture.componentRef.setInput('label', 'Metadata');
    fixture.componentRef.setInput('value', '{"action":"update"}');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Metadata');
    expect(fixture.nativeElement.textContent).toContain('"action"');
  });

  it('renders empty state when metadata is absent', () => {
    fixture.componentRef.setInput('value', '');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Sem dados registrados');
  });
});
