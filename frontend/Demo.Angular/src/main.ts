import {Component,inject} from '@angular/core';
import {bootstrapApplication} from '@angular/platform-browser';
import {HttpClient,provideHttpClient} from '@angular/common/http';
type School={id:string;name:string;region:string};
@Component({selector:'app-root',standalone:true,template:`<main><h1>School catalog</h1><p>.NET + Kubernetes demo</p><input #name placeholder="School name"><input #region placeholder="Region"><button (click)="add(name.value,region.value)">Add</button><p>{{error}}</p>@for(s of schools;track s.id){<article>{{s.name}} — {{s.region}}</article>}</main>`,styles:[`main{max-width:750px;margin:50px auto;font:16px system-ui}article,input,button{padding:12px;margin:5px;border:1px solid #ccd;border-radius:8px}button{background:#345ac4;color:white}`]})
class App {http=inject(HttpClient);schools:School[]=[];error='';constructor(){this.load()}load(){this.http.get<{success:boolean;data:School[];traceId:string}>('/api/schools').subscribe({next:s=>this.schools=s.data,error:()=>this.error='API unavailable'})}add(name:string,region:string){this.http.post('/api/schools',{name,region}).subscribe({next:()=>{this.error='';this.load()},error:()=>this.error='Unable to add school'})}}
bootstrapApplication(App,{providers:[provideHttpClient()]});
