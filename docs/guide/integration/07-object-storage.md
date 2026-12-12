# PostgreSQL faylini S3 yoki MinIO’ga arxivlash

`./scripts/start.ps1 -Storage` [MinIO va bucket-init](../../../docker/optional/storage.compose.yaml) ni qo‘shadi. [MinIO konsoli](http://localhost:9001) uchun `MINIO_ROOT_USER` va `MINIO_ROOT_PASSWORD` kerak. `demo-archive` bucket yaratiladi.

1. Angular Enterprise oynasida fayl yuklang. `POST /api/enterprise/files` JSON body’da `name` va Base64 `data` oladi. Hajm 1 baytdan 1 MiB gacha. Kvota tenant bo‘yicha hisoblanadi.
2. Admin `PUT /api/enterprise/files/{id}/archive` amalini bajaradi. [FilesController](../../../src/Demo.WebAPI/Controllers/Enterprise/FilesController.cs) ruxsatni tekshiradi va `enterprise/{tenantId}/files/{fileId}` kalitiga nusxa yozadi.
3. Muvaffaqiyatli javobdagi `archived=true` ni va bucketni ko‘ring. Asl fayl DB’da qoladi. `DELETE` PostgreSQL nusxasini o‘chiradi, arxiv saqlash muddati bucket siyosatiga bog‘liq.

[DI](../../../src/Demo.Infrastructure/Storage/ObjectStorageExtensions.cs) `Storage__Bucket` bo‘lmasa adapterni o‘chiradi. MinIO uchun `Storage__Endpoint`, `Storage__AccessKey`, `Storage__SecretKey` kerak. AWS’da `Storage__Bucket` va kerak bo‘lsa `Storage__Region` bering, SDK xizmat roli orqali credential oladi. Serverda HTTPS, cheklangan bucket huquqi, antivirus va saqlash siyosatini muhitga moslang.
