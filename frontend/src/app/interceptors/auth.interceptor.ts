import { HttpInterceptorFn } from "@angular/common/http";

export const authInterceptor : HttpInterceptorFn = (req, next) => {
    const storedUsers = [localStorage.getItem('user'), sessionStorage.getItem('user')];

    for (const storedUser of storedUsers) {
        if (!storedUser) continue;

        try {
            const userData = JSON.parse(storedUser);
            const token = userData?.token ?? userData?.Token;

            if (typeof token === 'string' && token.trim()) {
                return next(req.clone({
                    setHeaders: { Authorization: `Bearer ${token}` }
                }));
            }
        } catch {
            // Ignore invalid stored sessions; the request will be handled as unauthenticated.
        }
    }

    return next(req);
};
