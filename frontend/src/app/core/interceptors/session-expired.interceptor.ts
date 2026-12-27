import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { AuthenticationService } from '../services/authentication.service';

export const sessionExpiredInterceptor: HttpInterceptorFn = (req, next) => {
  const authenticationService = inject(AuthenticationService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Token recusado volta sem corpo. Senha errada também é 401, mas traz a
      // mensagem da API e é tratada por quem fez o pedido.
      if (error.status === 401 && !error.error)
        authenticationService.expireSession();

      return throwError(() => error);
    })
  );
};
