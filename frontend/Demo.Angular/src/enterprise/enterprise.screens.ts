export type Action = {
    label: string;
    method: 'POST' | 'PUT' | 'DELETE';
    path: string;
    example: Record<string, unknown>;
};
export type Screen = { title: string; path: string; actions?: Action[] };
export const screens: Screen[] = [
    { title: 'Umumiy ko‘rinish', path: 'dashboard' },
    { title: 'Profil', path: 'identity' },
    { title: 'Huquqlar', path: 'permissions' },
    {
        title: 'Foydalanuvchilar',
        path: 'members',
        actions: [
            {
                label: 'A’zoni saqlash',
                method: 'PUT',
                path: 'members',
                example: { subject: 'lab-editor', displayName: 'Editor', role: 'editor', active: true },
            },
        ],
    },
    {
        title: 'Tashkilotlar',
        path: 'organizations',
        actions: [
            {
                label: 'Tashkilot qo‘shish',
                method: 'POST',
                path: 'organizations',
                example: { name: 'Tashkilot A' },
            },
            {
                label: 'Nomini o‘zgartirish',
                method: 'PUT',
                path: 'organizations/{id}',
                example: { name: 'Yangi nom' },
            },
        ],
    },
    {
        title: 'Hujjatlar / Workflow',
        path: 'documents',
        actions: [
            { label: 'Yangi hujjat', method: 'POST', path: 'documents', example: { title: 'Ariza' } },
            {
                label: 'Tasdiqlashga yuborish',
                method: 'POST',
                path: 'documents/{id}/submit',
                example: { version: 1 },
            },
            {
                label: 'Qaror',
                method: 'POST',
                path: 'documents/{id}/decision',
                example: { version: 2, decision: 'approved' },
            },
        ],
    },
    { title: 'Hujjat tarixi', path: 'documents/{id}/history' },
    { title: 'Audit', path: 'audit' },
    {
        title: 'Xabarlar',
        path: 'notifications',
        actions: [
            {
                label: 'Xabar yuborish',
                method: 'POST',
                path: 'notifications',
                example: { recipient: 'lab-admin', message: 'Salom' },
            },
            {
                label: 'O‘qilgan deb belgilash',
                method: 'POST',
                path: 'notifications/{id}/read',
                example: {},
            },
        ],
    },
    {
        title: 'Fayllar',
        path: 'files',
        actions: [{ label: 'Faylni o‘chirish', method: 'DELETE', path: 'files/{id}', example: {} }],
    },
    { title: 'Hisobotlar', path: 'reports' },
    {
        title: 'Integratsiya',
        path: 'integration/events',
        actions: [
            {
                label: 'Event qabul qilish',
                method: 'POST',
                path: 'integration/events',
                example: { key: 'sample-event-1', payload: { type: 'example' } },
            },
        ],
    },
    {
        title: 'Background Jobs',
        path: 'jobs',
        actions: [
            { label: 'Hisobot navbatga qo‘yish', method: 'POST', path: 'jobs/summary', example: {} },
        ],
    },
    { title: 'Qidiruv', path: 'search' },
    {
        title: 'Sozlamalar',
        path: 'settings',
        actions: [
            {
                label: 'Sozlama saqlash',
                method: 'PUT',
                path: 'settings',
                example: { key: 'locale', value: 'uz' },
            },
        ],
    },
    { title: 'Tarjimalar', path: 'localization' },
    {
        title: 'Import / Export',
        path: 'export/organizations',
        actions: [
            {
                label: 'Import qilish',
                method: 'POST',
                path: 'import/organizations',
                example: { names: ['Tashkilot B', 'Tashkilot C'] },
            },
        ],
    },
    {
        title: 'Kvotalar',
        path: 'quota',
        actions: [
            { label: 'Limit o‘rnatish', method: 'PUT', path: 'quota', example: { limit: 10000 } },
            {
                label: 'Fayl kvotasi (byte)',
                method: 'PUT',
                path: 'quota/files',
                example: { limit: 104857600 },
            },
        ],
    },
];
