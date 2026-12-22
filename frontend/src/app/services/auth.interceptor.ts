import { HttpInterceptorFn } from '@angular/common/http';

export const API_URL = 'http://localhost:5293/api';
export const TOKEN_KEY = 'lumi_token';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = localStorage.getItem(TOKEN_KEY);

  if (!token || !req.url.startsWith(API_URL)) {
    return next(req);
  }

  const authReq = req.clone({
    setHeaders: {
      Authorization: `Bearer ${token}`
    }
  });

  return next(authReq);
};
