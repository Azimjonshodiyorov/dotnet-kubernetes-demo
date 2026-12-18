# Clean Architecture va dependency inversion

[← Mundarija](../README.md)

## Nega kerak?
Biznes qoidalarini framework va DBdan mustaqil saqlaydi.

## Vizual ishlash prinsipi

![Qatlamlar va ularning vazifalari](../../images/clean-architecture.svg)

```mermaid
flowchart TD
 WebAPI --> Application --> Domain
 Infrastructure --> Application
 Persistence --> Application
```

## Qanday ishlaydi?
Domain entity/invariant; Application use-case, port, Result; Persistence SQL; Infrastructure tashqi adapter; WebAPI composition root. ProjectReference yo'nalishi tashqaridan ichkariga. Worker ham composition root.

## Yangi loyihada qanday qo'llanadi?
Yangi feature: entity → command/query → validator → repository port → SQL adapter → controller → tests. DTO bilan domain entityni ajrating; avtomatik mapper majburiy emas.

## Qanday tekshiriladi?
Domain assembly tashqi Demo projectlariga reference qilmasin; Application Infrastructurega reference qilmasin.

## Repositorydagi amaliy manba
[Schools use case](../../../src/Demo.Application/Features/Schools/Schools.cs) · [Holat jadvali](../STATUS.md)
