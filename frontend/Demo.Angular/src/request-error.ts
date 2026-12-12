import { HttpErrorResponse } from '@angular/common/http';

export function requestError(error: HttpErrorResponse, fallback: string): string {
    const requestId = error.headers.get('X-Request-Id');
    const message = {
        0: 'Server bilan aloqa uzildi. Ulanishni tekshiring.',
        400: 'Kiritilgan ma’lumotlarni tekshiring.',
        401: 'Tizimga qayta kiring.',
        403: 'Ushbu amal uchun huquqingiz yetarli emas.',
        404: 'So‘ralgan ma’lumot topilmadi.',
        409: 'Ma’lumot o‘zgargan. Ro‘yxatni yangilang.',
        413: 'Yuborilgan ma’lumot hajmi ruxsat etilgan limitdan oshgan.',
        429: 'So‘rovlar juda ko‘p. Birozdan keyin qayta urinib ko‘ring.',
    } as Record<number, string>;
    return [message[error.status] ?? fallback, requestId ? 'ID ' + requestId : ''].join(' ').trim();
}
