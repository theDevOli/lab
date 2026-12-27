import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AuthenticationService } from '../services/authentication.service';

export const authGuard: CanActivateFn = async (route, state) => {
  const authenticationService = inject(AuthenticationService);
  // Precisa vir antes do await: depois dele, inject() não funciona mais.
  const router = inject(Router);

  if (authenticationService.auth().isLogin) return true;

  const token = authenticationService.getToken();
  if (token && (await authenticationService.isAuthenticated())) return true;

  localStorage.removeItem('token');

  return router.createUrlTree(['/login']);
};
