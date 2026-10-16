import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { TestBed } from '@angular/core/testing';

import { FormErrorMapper } from '@core/errors/form-error-mapper';

describe('FormErrorMapper', () => {
  it('should map API field errors to matching form controls', () => {
    TestBed.configureTestingModule({});
    const mapper = TestBed.inject(FormErrorMapper);
    const form = new FormGroup({
      email: new FormControl('invalid'),
      password: new FormControl(''),
    });
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        status: 400,
        message: 'Validation failed.',
        errors: [{ field: 'Email', error: 'E-mail já está em uso.' }],
      },
    });

    const result = mapper.applyApiError(form, error);

    expect(result).toBeNull();
    expect(mapper.getApiError(form.controls.email)).toBe('E-mail já está em uso.');
    expect(form.controls.email.touched).toBe(true);
  });

  it('should return a general message when no field can be mapped', () => {
    TestBed.configureTestingModule({});
    const mapper = TestBed.inject(FormErrorMapper);
    const form = new FormGroup({
      email: new FormControl('invalid'),
    });
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        status: 400,
        message: 'Revise os dados informados.',
        errors: [{ field: 'unknown', error: 'Campo inválido.' }],
      },
    });

    const result = mapper.applyApiError(form, error);

    expect(result).toBe('Revise os dados informados.');
    expect(mapper.getApiError(form.controls.email)).toBeNull();
  });

  it('should map nested API fields by final segment and casing', () => {
    TestBed.configureTestingModule({});
    const mapper = TestBed.inject(FormErrorMapper);
    const form = new FormGroup({
      ownerUserId: new FormControl(''),
    });
    const error = new HttpErrorResponse({
      status: 400,
      error: {
        status: 400,
        message: 'Validation failed.',
        errors: [{ field: 'request.OwnerUserId', error: 'Selecione um owner válido.' }],
      },
    });

    const result = mapper.applyApiError(form, error);

    expect(result).toBeNull();
    expect(mapper.getApiError(form.controls.ownerUserId)).toBe('Selecione um owner válido.');
  });
});
