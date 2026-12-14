import assert from 'node:assert/strict';
const base=process.env.API_URL??'http://localhost:5100';
async function request(method,path,data,token,status=200){
 const response=await fetch(base+'/'+path,{method,headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:data===undefined?undefined:JSON.stringify(data)});
 const body=await response.text();
 assert.equal(response.status,status,method+' '+path+' '+body);
 return body?JSON.parse(body):null;
}
const get=(p,t)=>request('GET',p,undefined,t);
const post=(p,d,t,s)=>request('POST',p,d,t,s);
const put=(p,d,t,s=204)=>request('PUT',p,d,t,s);
const sessions={};
for(const name of ['Cliente','Mateo','Joel','Thiago','Admin']){
 sessions[name]=await post('api/auth/login',{email:name+'@gmail.com',password:'Demo1234'});
 assert(sessions[name].usuario.id>0);console.log('OK login '+name);
}
const c=sessions.Cliente.token,a=sessions.Admin.token,m=sessions.Mateo.token;
await request('GET','api/auth/perfil',undefined,undefined,401);
await post('api/servicios',{nombre:'Denegado',precio:1,duracionMinutos:30},c,403);
await request('GET','api/barberos/2/horarios',undefined,m,403);
console.log('OK autorización por rol y propietario');
const date=new Date();date.setUTCDate(date.getUTCDate()+14);
while(date.getUTCDay()!==1)date.setUTCDate(date.getUTCDate()+1);
const day=date.toISOString().slice(0,10);
const available=(id,ids=[1],d=day)=>get('api/turnos/disponibilidad?barberoId='+id+'&fecha='+d+'&'+ids.map(x=>'servicios='+x).join('&'),c);
const d1=await available(1),d2=await available(2);
assert.equal(d1.duracion,30);assert.equal(d2.duracion,60);
const all=await available(1,[1,2,3]);assert.equal(all.duracion,60);assert.equal(all.total,950);
const original=await get('api/barberos/1/horarios',m);
let turno;
try{
 const body={barberoId:1,inicio:all.horarios[0],servicios:[1,2,3]};
 const responses=await Promise.all([1,2].map(()=>fetch(base+'/api/turnos',{method:'POST',headers:{'Content-Type':'application/json',Authorization:'Bearer '+c},body:JSON.stringify(body)})));
 assert.deepEqual(responses.map(r=>r.status).sort(),[200,409]);
 turno=await responses.find(r=>r.status===200).json();
 const partial=new Date(turno.inicio+'Z');partial.setUTCMinutes(partial.getUTCMinutes()+30);
 await post('api/turnos',{barberoId:1,inicio:partial.toISOString().slice(0,19),servicios:[1]},c,409);
 const changed=structuredClone(original);changed[0].horaInicio=partial.toISOString().slice(11,19);
 await put('api/barberos/1/horarios',changed,m,409);
 await put('api/turnos/'+turno.id+'/estado',{estado:'Cancelado'},c);
 assert((await available(1,[1,2,3])).horarios.includes(turno.inicio));
 await put('api/barberos/1/horarios',changed,m);
 await put('api/barberos/1/horarios',original,m);
 console.log('OK disponibilidad, concurrencia, solapamientos, cancelación y horarios');
}finally{
 if(turno){const ts=await get('api/turnos',c);if(ts.find(x=>x.id===turno.id)?.estado==='Confirmado')await put('api/turnos/'+turno.id+'/estado',{estado:'Cancelado'},c);}
 await put('api/barberos/1/horarios',original,m);
}
date.setUTCDate(date.getUTCDate()+6);assert.equal((await available(1,[1],date.toISOString().slice(0,10))).horarios.length,0);
const products=await get('api/productos');
const p=products[0],q=products[1];
const order=await post('api/pedidos',{lineas:[{productoId:p.id,cantidad:2}]},c);
assert.equal(order.estado,'PendienteDePago');assert.equal((await get('api/productos/'+p.id)).stock,p.stock-2);
await post('api/pedidos',{lineas:[{productoId:p.id,cantidad:1},{productoId:q.id,cantidad:q.stock+1}]},c,409);
assert.equal((await get('api/productos/'+p.id)).stock,p.stock-2);
await Promise.all([1,2].map(()=>put('api/pedidos/'+order.id+'/estado',{estado:'Cancelado'},a)));
assert.equal((await get('api/productos/'+p.id)).stock,p.stock);
console.log('OK compra, rollback y devolución de stock exactamente una vez');
const stamp=Date.now();
for(const [path,data] of [
 ['servicios',{nombre:'Prueba '+stamp,descripcion:'Verificación',precio:123,duracionMinutos:15,activo:true}],
 ['productos',{nombre:'Prueba '+stamp,descripcion:'Verificación',precio:10,stock:2,activo:true}],
 ['imagenes-inicio',{imagenUrl:'/images/provisional.svg',textoAlternativo:'Prueba '+stamp,orden:99,activo:true}],
 ['barberos',{nombre:'Prueba '+stamp,email:'prueba.'+stamp+'@example.invalid',password:'Prueba1234',activo:true}]
]){
 const id=await post('api/'+path,data,a);
 if(path==='barberos')assert.equal((await get('api/barberos/'+id+'/horarios',a)).length,6);
 await put('api/'+path+'/'+id,{...data,activo:false},a,200);
 await put('api/'+path+'/'+id,{...data,activo:true},a,200);
 await put('api/'+path+'/'+id,{...data,activo:false},a,200);
}
console.log('OK CRUD y reactivación de servicios, productos, imágenes y barberos');
console.log('PRUEBAS COMPLETADAS. Registros de prueba conservados como cancelados o inactivos.');
