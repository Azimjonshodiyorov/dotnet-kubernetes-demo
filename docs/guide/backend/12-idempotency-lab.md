# Bir xil so‘rovni ikki marta yuborish

Anonim lokal muhitda quyidagi PowerShell misoli faqat bitta maktab yaratishi kerak.

~~~powershell
$headers = @{ 'Idempotency-Key' = [guid]::NewGuid().ToString() }
$req = @{
    Uri = 'http://localhost:8080/api/v1/schools'
    Method = 'Post'
    Headers = $headers
    ContentType = 'application/json'
    Body = '{"name":"Atlas","region":"Navoiy"}'
}
$first = Invoke-RestMethod @req
$second = Invoke-RestMethod @req
$first.data.id -eq $second.data.id
~~~

Kutilgan natija `True`. Har bir javobning `traceId` maydoni alohida. Kalitni saqlab, regionni o‘zgartirsangiz `409` qaytadi. So‘rov muddati o‘tib ketsa, aynan avvalgi kalit va body bilan qayta yuboring. Yangi amal uchun yangi kalit oling. Kalit uzunligi 128 belgigacha, amal muddati 24 soat. `POST /api/schools` eski yo‘li dublikatlarni ajratmaydi. Redis yoqilganda ikkala yozish yo‘li ham ro‘yxat keshini bekor qiladi.

Boshqa loyihada kalitga tenant va issuer chegarasini qo‘shing. Tranzaksiyani majburan bekor qilish, parallel so‘rov, expiry hamda takroriy event holatlarini ajratilgan bazada tekshiring.
