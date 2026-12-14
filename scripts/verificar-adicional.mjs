import assert from 'node:assert/strict';
const base='http://localhost:5100';
async function req(method,path,data,token,status=200){
 const r=await fetch(base+path,{method,headers:{'Content-Type':'application/json',...(token?{Authorization:'Bearer '+token}:{})},body:data===undefined?undefined:JSON.stringify(data)});
 const text=await r.text();assert.equal(r.status,status,path+' '+text);return text?JSON.parse(text):null;
}
const admin=await req('POST','/api/auth/login',{email:'Admin@gmail.com',password:'Demo1234'});
const cliente=await req('POST','/api/auth/login',{email:'Cliente@gmail.com',password:'Demo1234'});
const a=admin.token,c=cliente.token;
const turnos=await req('GET','/api/turnos',undefined,c);
const pedidos=await req('GET','/api/pedidos',undefined,c);
assert(turnos.some(t=>t.estado==='Cancelado'));assert(pedidos.some(p=>p.estado==='Cancelado'));
console.log('OK historial persistente tras reiniciar API');
const nombre='Registro de prueba '+Date.now();
const email='registro.'+Date.now()+'@example.invalid';
const u=await req('POST','/api/auth/registro',{nombre,email,password:'Prueba1234',rol:'Administrador',rolId:3});
assert.equal(u.rol,'Cliente');
const sesion=await req('POST','/api/auth/login',{email,password:'Prueba1234'});
await req('PUT','/api/auth/perfil',{nombre:nombre+' actualizado'},sesion.token);
assert.equal((await req('GET','/api/auth/perfil',undefined,sesion.token)).nombre,nombre+' actualizado');
await req('POST','/api/auth/registro',{nombre,email,password:'Prueba1234'},undefined,409);
console.log('OK registro exclusivo Cliente, perfil y correo único');
const fecha=new Date();fecha.setUTCDate(fecha.getUTCDate()+21);while(fecha.getUTCDay()!==1)fecha.setUTCDate(fecha.getUTCDate()+1);
const day=fecha.toISOString().slice(0,10);
const query='/api/turnos/disponibilidad?barberoId=1&fecha='+day+'&servicios=1';
const disp=await req('GET',query,undefined,c);
const reserva=await req('POST','/api/turnos',{barberoId:1,inicio:disp.horarios[0],servicios:[1],usuarioId:u.id},a);
assert.equal(reserva.usuarioId,u.id);
await req('PUT','/api/turnos/'+reserva.id+'/estado',{estado:'Cancelado'},c,403);
const barberos=await req('GET','/api/barberos?todos=true',undefined,a);
const b=barberos.find(x=>x.id===1);
const original={intervaloTurnosMinutos:b.intervaloTurnosMinutos,servicios:b.servicios};
const nuevo=structuredClone(original);nuevo.servicios.find(s=>s.servicioId===1).duracionMinutos=45;
try{
 await req('PUT','/api/barberos/1/configuracion',nuevo,a,204);
 assert.equal((await req('GET',query,undefined,c)).duracion,45);
 const historial=await req('GET','/api/turnos',undefined,sesion.token);
 assert.equal(historial.find(t=>t.id===reserva.id).servicios[0].duracion,30);
}finally{
 await req('PUT','/api/barberos/1/configuracion',original,a,204);
 await req('PUT','/api/turnos/'+reserva.id+'/estado',{estado:'Cancelado'},a,204);
}
console.log('OK reserva administrativa para cliente, propiedad y duración histórica');
await req('POST','/api/productos',{nombre:'Inválido',descripcion:'Prueba',precio:-1,stock:-1},a,400);
const antes=await req('GET','/api/turnos/disponibilidad?barberoId=1&fecha=2020-01-01&servicios=1',undefined,c);
assert.equal(antes.horarios.length,0);
const sabado=new Date(fecha);sabado.setUTCDate(sabado.getUTCDate()+5);
assert.equal((await req('GET','/api/turnos/disponibilidad?barberoId=2&fecha='+sabado.toISOString().slice(0,10)+'&servicios=1',undefined,c)).horarios.length,0);
console.log('OK precios y stock negativos, pasado y sábado de Joel');
const png=Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+a2ioAAAAASUVORK5CYII=','base64');
const form=new FormData();form.append('archivo',new Blob([png],{type:'image/png'}),'prueba.png');
const uploaded=await fetch(base+'/api/archivos',{method:'POST',headers:{Authorization:'Bearer '+a},body:form});
assert.equal(uploaded.status,200);const image=await uploaded.json();assert.equal((await fetch(base+image.url)).status,200);
const bad=new FormData();bad.append('archivo',new Blob(['no es imagen'],{type:'image/png'}),'falsa.png');
assert.equal((await fetch(base+'/api/archivos',{method:'POST',headers:{Authorization:'Bearer '+a},body:bad})).status,400);
const cors=await fetch(base+'/api/productos',{headers:{Origin:'http://localhost:5200'}});
assert.equal(cors.headers.get('access-control-allow-origin'),'http://localhost:5200');
console.log('OK carga de imagen, rechazo de formato falso y CORS');
console.log('PRUEBAS ADICIONALES COMPLETADAS. Cuenta de cliente e imagen de prueba conservadas.');
