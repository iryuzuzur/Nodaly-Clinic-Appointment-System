// Host frontend on the SAME origin as the API. No database credentials in JS.
const API = '/clinic-management/api';
let csrf = '';
export async function request(path, method = 'GET', body) {
  const headers = {Accept: 'application/json'};
  if (method !== 'GET') {headers['Content-Type'] = 'application/json'; if (csrf) headers['X-CSRF-Token'] = csrf;}
  const res = await fetch(API + path, {method, headers, credentials:'same-origin', ...(method === 'GET' ? {} : {body: JSON.stringify(body ?? {})})});
  const json = await res.json();
  if (!res.ok || !json.success) throw new Error(json.error?.message || `HTTP ${res.status}`);
  return json.data;
}
export async function login(username, password) {
  const user = await request('/auth/login','POST',{username,password}); csrf = user.csrf;
  // UI must route to mandatory password change or appropriate role screen.
  return user;
}
export async function restoreSession() {const user = await request('/auth/me'); csrf = user.csrf; return user;}
export async function changePassword(current_password,new_password) {const result=await request('/auth/change-password','POST',{current_password,new_password});csrf='';return result;}
export async function logout() {await request('/auth/logout','POST');csrf='';}
export const registerPatient = form => request('/auth/register','POST',form);
export const searchPatients = query => request('/patients?q='+encodeURIComponent(query));
export const addPatient = form => request('/patients','POST',form);
export const updatePatient = (id,form) => request(`/patients/${id}`,'PUT',form);
export async function deletePatient(id) {if (!window.confirm('Delete or archive this patient?')) return;return request(`/patients/${id}`,'DELETE',{confirm:true});}
export const availableSlots = (doctor,date) => request(`/doctors/${doctor}/availability?date=${encodeURIComponent(date)}`);
export const bookAppointment = form => request('/appointments','POST',form);
export const dashboardAppointments = status => request('/appointments'+(status?'?status='+encodeURIComponent(status):''));
export const approveAppointment = id => request(`/appointments/${id}/approve`,'PATCH');
export async function cancelAppointment(id) {if (!window.confirm('Cancel appointment?')) return;return request(`/appointments/${id}/cancel`,'PATCH',{confirm:true});}
export const saveConsultation = (id,form) => request(`/appointments/${id}/consultation`,'POST',form);
// Display user-provided strings via element.textContent, not innerHTML.
// Example form integration: catch rejected promises, display message as textContent,
// and never rely on hidden UI buttons as an authorization mechanism.
