import {
  countTotalEntities,
  groupEntitiesByType,
  retentionLabel,
  totalAnonymized,
} from '@features/lgpd/models/lgpd.models';

describe('lgpd models', () => {
  it('groups export entities by type', () => {
    const groups = groupEntitiesByType([
      { entityType: 'Lead', id: '1' },
      { entityType: 'Contact', id: '2' },
      { entityType: 'Lead', id: '3' },
    ]);

    expect(groups.find((group) => group.type === 'Lead')?.entities.length).toBe(2);
    expect(groups.find((group) => group.type === 'Contact')?.entities.length).toBe(1);
  });

  it('counts export and anonymization totals', () => {
    expect(countTotalEntities({ entities: [{ id: '1' }, { id: '2' }] })).toBe(2);
    expect(totalAnonymized({ leads: 1, contacts: 2, activities: 3 })).toBe(6);
  });

  it('formats retention labels', () => {
    expect(retentionLabel({ entityType: 'Lead', dataType: 'PersonalData' })).toBe(
      'Lead / PersonalData',
    );
  });
});
