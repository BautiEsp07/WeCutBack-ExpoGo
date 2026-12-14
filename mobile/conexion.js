// Expo Go obtiene la dirección de la computadora desde Metro.
function esIPv4Local(host) {
  if (!/^\d{1,3}(\.\d{1,3}){3}$/.test(host)) return false;
  const [a,b,c,d] = host.split('.').map(Number);
  if ([a,b,c,d].some(n => n > 255)) return false;
  return a === 10 || (a === 172 && b >= 16 && b <= 31) || (a === 192 && b === 168) || (a === 169 && b === 254) || (a === 100 && b >= 64 && b <= 127);
}
export function urlDesdeMetro(hostUri) {
  const host = String(hostUri || '').trim().replace(/^[a-z][a-z0-9+.-]*:\/\//i, '').split(/[/:?#]/)[0];
  return esIPv4Local(host) ? `http://${host}:5200` : '';
}
export function normalizarDireccion(valor) {
  const host = valor.trim().replace(/^https?:\/\//i, '').replace(/\/$/, '').replace(/:5200$/, '');
  return esIPv4Local(host) ? `http://${host}:5200` : '';
}
