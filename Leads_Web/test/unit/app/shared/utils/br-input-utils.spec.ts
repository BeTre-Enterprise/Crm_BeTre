import { FormControl } from '@angular/forms';

import {
  brazilianPhoneValidator,
  cnpjValidator,
  cpfCnpjValidator,
  formatBrazilianPhone,
  formatCnpj,
  formatCpf,
  formatCpfCnpj,
  isValidBrazilianPhone,
  isValidCnpj,
  isValidCpf,
} from '@shared/utils/br-input-utils';

describe('br-input-utils', () => {
  it('formats Brazilian documents and phones', () => {
    expect(formatCpf('52998224725')).toBe('529.982.247-25');
    expect(formatCnpj('11222333000181')).toBe('11.222.333/0001-81');
    expect(formatCpfCnpj('11222333000181')).toBe('11.222.333/0001-81');
    expect(formatBrazilianPhone('41999999999')).toBe('(41) 99999-9999');
    expect(formatBrazilianPhone('4133334444')).toBe('(41) 3333-4444');
  });

  it('validates CPF, CNPJ and telephone values', () => {
    expect(isValidCpf('529.982.247-25')).toBe(true);
    expect(isValidCpf('111.111.111-11')).toBe(false);
    expect(isValidCnpj('11.222.333/0001-81')).toBe(true);
    expect(isValidCnpj('11.111.111/1111-11')).toBe(false);
    expect(isValidBrazilianPhone('(41) 99999-9999')).toBe(true);
    expect(isValidBrazilianPhone('(00) 99999-9999')).toBe(false);
  });

  it('keeps empty optional fields valid', () => {
    expect(cnpjValidator(new FormControl(''))).toBeNull();
    expect(cpfCnpjValidator(new FormControl(''))).toBeNull();
    expect(brazilianPhoneValidator(new FormControl(''))).toBeNull();
  });
});
