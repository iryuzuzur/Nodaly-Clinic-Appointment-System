<?php
require dirname(__DIR__).'/app/core.php';require dirname(__DIR__).'/app/auth.php';require dirname(__DIR__).'/app/clinic.php';require dirname(__DIR__).'/app/admin.php';require dirname(__DIR__).'/app/backup.php';
$n=0;
function check(bool $ok,string $name): void {global $n;if(!$ok)throw new RuntimeException('FAIL '.$name);$n++;echo 'PASS '.$name.PHP_EOL;}
function rejects(callable $fn,string $name):void {try{$fn();}catch(ApiError $e){check($e->status===422,$name);return;}throw new RuntimeException('FAIL '.$name);}
check(timev(['x'=>'09:30'],'x')==='09:30:00','time normalization');
rejects(fn()=>timev(['x'=>'24:00'],'x'),'invalid time');
rejects(fn()=>datev(['x'=>'2026-02-30'],'x'),'invalid date');
check(datev(['x'=>'2028-02-29'],'x')==='2028-02-29','leap date');
rejects(fn()=>usernamev(['username'=>'bad user']),'username format');
rejects(fn()=>passwordv(['password'=>'short']),'password minimum');
rejects(fn()=>idv(['x'=>0],'x'),'invalid ID');
rejects(fn()=>confirmed(['confirm'=>'true']),'confirmation type');
rejects(fn()=>choice(['role'=>'root'],'role',['Patient','Admin']),'role whitelist');
check(password_verify('TestOnly123!',password_hash('TestOnly123!',PASSWORD_DEFAULT)),'password hashing');
check(count(patient_fields(['full_name'=>'Test Patient','birthdate'=>'2000-01-01','sex'=>'Female','contact_no'=>'09000000000','address'=>'Test address']))===5,'patient validation');
echo "$n pure-function checks passed; no database used.".PHP_EOL;
