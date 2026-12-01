<?php
declare(strict_types=1);
ini_set('display_errors','0');error_reporting(E_ALL);
header('Content-Type: application/json; charset=utf-8');header('Cache-Control: no-store');header('X-Content-Type-Options: nosniff');header('Content-Security-Policy: default-src \'none\'; frame-ancestors \'none\'');
require dirname(__DIR__).'/app/core.php';require dirname(__DIR__).'/app/auth.php';require dirname(__DIR__).'/app/clinic.php';require dirname(__DIR__).'/app/admin.php';require dirname(__DIR__).'/app/backup.php';
try {
 $m=$_SERVER['REQUEST_METHOD'];$route=trim($_GET['route']??'','/');$parts=$route===''?[]:explode('/',$route);$resource=$parts[0]??'';
 if(count($parts)>4||!preg_match('#^[a-z0-9/-]*$#D',$route))fail(404,'Route not found');
 $isRestore=$route==='backups/restore'&&$m==='POST';$lock=maintenance_lock($isRestore);
 if(is_file(dirname(cfg()['lock_file']).'/restore-in-progress'))fail(503,'Maintenance in progress; contact the server operator');
 if($m==='GET'&&($route===''||$route==='health')){one('SELECT 1 AS ok');reply(['server'=>'online','database'=>'connected']);}
 start_session();
 if(!in_array($m,['GET','POST','PUT','PATCH','DELETE'],true))fail(405,'Method not allowed');
 if($m!=='GET'){if(!preg_match('#^application/json(?:\s*;|$)#i',$_SERVER['CONTENT_TYPE']??''))fail(415,'Content-Type must be application/json');$p=payload();}else $p=[];
 if($route==='auth/login'&&$m==='POST')reply(login($p));
 if($route==='auth/register'&&$m==='POST')reply(register_patient($p),201);
 $u=current_user(in_array($route,['auth/me','auth/logout','auth/change-password'],true));if($m!=='GET')csrf();
 if($route==='auth/me'&&$m==='GET')reply(['user_id'=>(int)$u['user_id'],'username'=>$u['username'],'role'=>$u['role'],'must_change_password'=>(bool)$u['must_change_password'],'csrf'=>$_SESSION['csrf']]);
 if($route==='auth/logout'&&$m==='POST'){audit((int)$u['user_id'],'logout');clear_session();reply(['logged_out'=>true]);}
 if($route==='auth/change-password'&&$m==='POST'){change_password($u,$p);reply(['login_required'=>true]);}
 if($resource==='backups'){role($u,'Admin');if($route==='backups'&&$m==='GET')reply(backup_files());if($route==='backups'&&$m==='POST')reply(make_backup((int)$u['user_id']),201);if($isRestore)reply(restore_backup($u,$p));fail(404,'Unknown backup route');}
 if($route==='activity-logs'&&$m==='GET'){role($u,'Admin');reply(rows('SELECT log_id,user_id,action,table_name,record_id,action_time FROM activity_logs ORDER BY log_id DESC LIMIT 200 OFFSET '.offsetv()));}
 $id=isset($parts[1])?idv(['id'=>$parts[1]],'id'):null;$action=$parts[2]??null;
 if($resource==='doctors'&&$id&&$action==='schedules'){if(count($parts)>4)fail(404,'Unknown route');$sid=isset($parts[3])?idv(['id'=>$parts[3]],'id'):null;reply(schedules_api($u,$m,$id,$sid,$p),$m==='POST'?201:200);}
 if($resource==='doctors'&&$id&&$action==='availability'&&$m==='GET'&&count($parts)===3){if($u['role']==='Doctor'&&profile_id($u,'doctors','doctor_id')!==$id)fail(403,'Access denied');reply(availability($id,datev($_GET,'date')));}
 if($resource==='appointments'&&$id&&$action==='consultation'&&count($parts)===3)reply(consultation_api($u,$m,$id,$p),$m==='POST'?201:200);
 if(count($parts)>3||($action&&!in_array($resource,['appointments','users'],true)))fail(404,'Unknown route');
 $result=match($resource){'patients'=>patients_api($u,$m,$id,$p),'doctors'=>doctors_api($u,$m,$id,$p),'appointments'=>appointments_api($u,$m,$id,$action,$p),'users'=>users_api($u,$m,$id,$action,$p),'staff'=>staff_api($u,$m,$id,$p),'notifications'=>notifications_api($u,$m,$id),default=>fail(404,'Route not found')};reply($result,$m==='POST'?201:200);
} catch(ApiError $e){http_response_code($e->status);echo json_encode(['success'=>false,'error'=>['message'=>$e->getMessage()]]);}catch(PDOException $e){$driver=(int)($e->errorInfo[1]??0);$code=in_array($driver,[1062,1213,1205,1451,1452],true)?409:500;http_response_code($code);error_log('Clinic database error: SQLSTATE '.$e->getCode().' driver '.$driver);echo json_encode(['success'=>false,'error'=>['message'=>$code===409?'Conflicting record or concurrent change; refresh and retry':'Database operation failed']]);}catch(Throwable $e){http_response_code(500);error_log('Clinic internal error: '.get_class($e));echo json_encode(['success'=>false,'error'=>['message'=>'Server error; check configuration or private server logs']]);}
