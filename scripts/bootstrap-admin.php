<?php
if(PHP_SAPI!=='cli')exit(1);
require dirname(__DIR__).'/app/core.php';require dirname(__DIR__).'/app/auth.php';
$lock=maintenance_lock(true);if(one('SELECT user_id FROM users LIMIT 1'))exit("Bootstrap requires an empty users table.\n");
$name=trim(readline('Admin full name: '));$username=trim(readline('Admin username: '));$password=bin2hex(random_bytes(16));
try{$id=tx(function()use($name,$username,$password){run("INSERT INTO users(username,password_hash,role,full_name,must_change_password) VALUES(?,?,'Admin',?,1)",[usernamev(['username'=>$username]),password_hash($password,PASSWORD_DEFAULT),strv(['name'=>$name],'name',150)]);$id=(int)db()->lastInsertId();audit($id,'bootstrap','users',$id);return $id;});echo "Admin ID: $id\nTemporary password: $password\nChange it immediately after login.\n";}catch(Throwable $e){fwrite(STDERR,"Bootstrap failed: ".$e->getMessage()."\n");exit(1);}
