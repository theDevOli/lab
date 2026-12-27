import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

// As datas vêm do campo no formato aaaa-mm-dd, que se compara como texto.
export function afterDateValidator(
  otherControl: string,
  message: string
): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const other = control.parent?.get(otherControl)?.value;

    if (!control.value || !other || control.value > other) return null;

    return { message };
  };
}
