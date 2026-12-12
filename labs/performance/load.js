import http from 'k6/http';
import {check} from 'k6';
const rate=Number(__ENV.RATE || '10');
if(!Number.isInteger(rate)||rate<1||rate>100) throw Error('Local lab RATE must be 1..100');
export const options={
 scenarios:{read:{executor:'constant-arrival-rate',rate,timeUnit:'1s',duration:'30s',preAllocatedVUs:20,maxVUs:100}},
 thresholds:{http_req_failed:['rate<0.01'],http_req_duration:['p(95)<200','p(99)<500'],dropped_iterations:['count==0'],checks:['rate>0.99']}
};
export default function(){
 const res=http.get('http://127.0.0.1:8080/api/schools',{timeout:'5s'});
 check(res,{'read succeeded':r=>r.status===200});
}
