import { Component, inject, signal } from '@angular/core';
import { JsonPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { finalize } from 'rxjs';

type Action = { label:string; method:'POST'|'PUT'|'DELETE'; path:string; fields:string[]; example:Record<string,unknown> };
type Screen = { title:string; path:string; actions?:Action[] };
const screens:Screen[] = [
 {title:'Umumiy ko‘rinish',path:'dashboard'},
 {title:'Profil',path:'identity'},
 {title:'Huquqlar',path:'permissions'},
 {title:'Foydalanuvchilar',path:'members',actions:[{label:'A’zoni saqlash',method:'PUT',path:'members',fields:[],example:{subject:'lab-editor',displayName:'Editor',role:'editor',active:true}}]},
 {title:'Tashkilotlar',path:'organizations',actions:[{label:'Tashkilot qo‘shish',method:'POST',path:'organizations',fields:[],example:{name:'Tashkilot A'}},{label:'Nomini o‘zgartirish',method:'PUT',path:'organizations/{id}',fields:['id'],example:{name:'Yangi nom'}}]},
 {title:'Hujjatlar / Workflow',path:'documents',actions:[
  {label:'Yangi hujjat',method:'POST',path:'documents',fields:[],example:{title:'Ariza'}},
  {label:'Tasdiqlashga yuborish',method:'POST',path:'documents/{id}/submit',fields:['id'],example:{version:1}},
  {label:'Qaror',method:'POST',path:'documents/{id}/decision',fields:['id'],example:{version:2,decision:'approved'}}]},
 {title:'Hujjat tarixi',path:'documents/{id}/history'},
 {title:'Audit',path:'audit'},
 {title:'Xabarlar',path:'notifications',actions:[
  {label:'Xabar yuborish',method:'POST',path:'notifications',fields:[],example:{recipient:'lab-admin',message:'Salom'}},
  {label:'O‘qilgan deb belgilash',method:'POST',path:'notifications/{id}/read',fields:['id'],example:{}}]},
 {title:'Fayllar',path:'files',actions:[{label:'Faylni o‘chirish',method:'DELETE',path:'files/{id}',fields:['id'],example:{}}]},
 {title:'Hisobotlar',path:'reports'},
 {title:'Integratsiya',path:'integration/events',actions:[{label:'Event qabul qilish',method:'POST',path:'integration/events',fields:[],example:{key:'sample-event-1',payload:{type:'example'}}}]},
 {title:'Background Jobs',path:'jobs',actions:[{label:'Hisobot navbatga qo‘yish',method:'POST',path:'jobs/summary',fields:[],example:{}}]},
 {title:'Qidiruv',path:'search'},
 {title:'Sozlamalar',path:'settings',actions:[{label:'Sozlama saqlash',method:'PUT',path:'settings',fields:[],example:{key:'locale',value:'uz'}}]},
 {title:'Tarjimalar',path:'localization'},
 {title:'Import / Export',path:'export/organizations',actions:[{label:'Import qilish',method:'POST',path:'import/organizations',fields:[],example:{names:['Tashkilot B','Tashkilot C']}}]},
 {title:'Kvotalar',path:'quota',actions:[{label:'Limit o‘rnatish',method:'PUT',path:'quota',fields:[],example:{limit:10000}},{label:'Fayl kvotasi (byte)',method:'PUT',path:'quota/files',fields:[],example:{limit:104857600}}]}
];

@Component({
 selector:'app-enterprise',
 imports:[JsonPipe],
 templateUrl:'./enterprise.component.html',
 styleUrl:'./enterprise.component.css'
})
export class EnterpriseComponent {
 private readonly http=inject(HttpClient);
 readonly screens=screens;
 readonly selected=signal(screens[0]);
 readonly action=signal<Action|null>(null);
 readonly data=signal<unknown>(null);
 readonly busy=signal(false);
 readonly error=signal('');
 readonly message=signal('');
 readonly input=signal('');
 readonly resourceId=signal('');
 readonly query=signal('');
 readonly cursor=signal('');
 readonly downloadId=signal('');
 private readonly url='/api/enterprise/';
 open(screen:Screen){
   if(this.busy())return;
   this.selected.set(screen);this.action.set(null);this.data.set(null);this.cursor.set('');this.resourceId.set('');
   this.error.set('');this.message.set('');
   if(screen.path!=='search'&&!screen.path.includes('{id}'))this.load();
 }
 load(){
   if(this.busy())return;
   let path=this.selected().path;
   if(path.includes('{id}')){
     const id=this.resourceId().trim();if(!/^[0-9a-fA-F-]{36}$/.test(id)){this.error.set('Resource UUID kiriting.');return;}
     path=path.replace('{id}',encodeURIComponent(id));
   }
   let query='';
   if(path==='search')query='?query='+encodeURIComponent(this.query());
   else if(this.cursor().trim())query='?'+(path==='audit'?'before':'after')+'='+encodeURIComponent(this.cursor().trim());
   this.request('GET',path+query);
 }
 choose(action:Action){
   this.action.set(action);this.input.set(JSON.stringify(action.example,null,2));this.resourceId.set('');
 }
 submit(){
   const action=this.action();if(!action||this.busy())return;
   let body:unknown;
   try{body=JSON.parse(this.input());}catch{this.error.set('JSON formati noto‘g‘ri.');return;}
   const id=this.resourceId().trim();
   if(action.fields.length&&!/^[0-9a-fA-F-]{36}$/.test(id)){this.error.set('Resource UUID kiriting.');return;}
   if(action.method==='DELETE'&&!window.confirm('Fayl o‘chirilsinmi?'))return;
   this.request(action.method,action.path.replace('{id}',encodeURIComponent(id)),action.method==='DELETE'?undefined:body);
 }
 upload(event:Event){
   const file=(event.target as HTMLInputElement).files?.[0];if(!file||this.busy())return;
   if(file.size<1||file.size>1048576){this.error.set('Fayl hajmi 1 MiB dan oshmasin.');return;}
   this.busy.set(true);const reader=new FileReader();
   reader.onerror=()=>{this.busy.set(false);this.error.set('Fayl o‘qilmadi.');};
   reader.onload=()=>{
     this.busy.set(false);
     const data=String(reader.result).split(',')[1];
     if(data)this.request('POST','files',{name:file.name,data});
   };
   reader.readAsDataURL(file);
 }
 download(){
   const id=this.downloadId().trim();if(this.busy()||!/^[0-9a-fA-F-]{36}$/.test(id))return;
   this.busy.set(true);this.error.set('');
   this.http.get(this.url+'files/'+encodeURIComponent(id),{responseType:'blob'}).pipe(finalize(()=>this.busy.set(false))).subscribe({
     next:blob=>this.saveBlob(blob,'attachment-'+id),error:e=>this.report(e)
   });
 }
 export(){
   if(this.data()===null)return;
   this.saveBlob(new Blob([JSON.stringify(this.data(),null,2)],{type:'application/json'}),'enterprise-page.json');
 }
 private saveBlob(blob:Blob,name:string){
   const url=URL.createObjectURL(blob);const a=document.createElement('a');a.href=url;a.download=name;a.click();
   setTimeout(()=>URL.revokeObjectURL(url),1000);
 }
 private request(method:string,path:string,body?:unknown){
   this.busy.set(true);this.error.set('');this.message.set('');
   this.http.request<{data:unknown}>(method,this.url+path,{body}).pipe(finalize(()=>this.busy.set(false))).subscribe({
     next:r=>{this.data.set(r.data);this.message.set('Muvaffaqiyatli bajarildi.');},
     error:e=>this.report(e)
   });
 }
 private report(e:HttpErrorResponse){
   this.error.set(e.status===401||e.status===403?'Kirish yoki huquq talab qilinadi.':
     'So‘rov bajarilmadi ('+e.status+'). '+(typeof e.error?.title==='string'?e.error.title:''));
 }
}
