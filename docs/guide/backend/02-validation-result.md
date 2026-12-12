# FluentValidation va Result Pattern

[← Mundarija](../README.md)

## Nega kerak?
Kutilgan biznes xatosini exceptiondan ajratadi.

## Vizual ishlash prinsipi
```mermaid
flowchart TD
 Request --> Validator --> UseCase --> Result
```

## Qanday ishlaydi?
DTO shape va uzunlik validator; domain invariant entity; DB unique/FK parallel yozuvlarda yakuniy himoya. Result<T> HTTP haqida bilmaydi. Field errorlarni alohida kod bilan qaytaring.

## Yangi loyihada qanday qo'llanadi?
CreateSchoolValidator orqali NotEmpty va MaximumLength; Result.Failure validation; controller statusga map qiladi. Async validatorni cancellation token bilan chaqiring.

## Qanday tekshiriladi?
Bo'sh nom, whitespace, limit, valid command, duplicate race test.

## Repositorydagi amaliy manba
[Manbani ochish](../../../src/Demo.Application/Features/Schools/CreateSchool.cs). Bu fayl namuna yoki amaldagi kod bo'lishi mumkin; [holat jadvali](../STATUS.md) orqali farqlang.
