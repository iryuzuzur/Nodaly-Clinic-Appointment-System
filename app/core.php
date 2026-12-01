<?php
declare(strict_types=1);
class ApiError extends RuntimeException { public int $status; function __construct(int $status,string $message){parent::__construct($message);$this->status=$status;} }
function fail(int $code,string $message): never {throw new ApiError($code,$message);}
function cfg(): array {static $c; if(!$c){$p=dirname(__DIR__).'/config/config.php'; if(!is_file($p)) throw new RuntimeException('Configuration missing'); $c=require $p; date_default_timezone_set($c['timezone']);} return $c;}
function db(): PDO {static $pdo; if(!$pdo){$c=cfg();$pdo=new PDO($c['dsn'],$c['db_user'],$c['db_password'],[PDO::ATTR_ERRMODE=>PDO::ERRMODE_EXCEPTION,PDO::ATTR_DEFAULT_FETCH_MODE=>PDO::FETCH_ASSOC,PDO::ATTR_EMULATE_PREPARES=>false]);$pdo->exec("SET time_zone = '+08:00'");} return $pdo;}
function run(string $sql,array $args=[]): PDOStatement {$s=db()->prepare($sql);$s->execute($args);return $s;}
function one(string $sql,array $args=[]): ?array {return run($sql,$args)->fetch()?:null;}
function rows(string $sql,array $args=[]): array {return run($sql,$args)->fetchAll();}
function tx(callable $fn): mixed {db()->beginTransaction();try{$v=$fn();db()->commit();return $v;}catch(Throwable $e){if(db()->inTransaction())db()->rollBack();throw $e;}}
function audit(?int $uid,string $action,?string $table=null,?int $id=null): void {run('INSERT INTO activity_logs(user_id,action,table_name,record_id) VALUES(?,?,?,?)',[$uid,$action,$table,$id]);}
function payload(): array {$raw=file_get_contents('php://input',false,null,0,65537);if(strlen($raw)>65536)fail(413,'Request too large');if($raw==='')return [];try{$x=json_decode($raw,true,512,JSON_THROW_ON_ERROR);}catch(JsonException){fail(400,'Invalid JSON');}if(!is_array($x)||array_is_list($x)&&$x!==[])fail(400,'JSON object required');return $x;}
function strv(array $p,string $k,int $max=255): string {if(!isset($p[$k])||!is_string($p[$k]))fail(422,"$k is required");$v=trim($p[$k]);if($v===''||strlen($v)>$max)fail(422,"Invalid $k");return $v;}
function idv(array $p,string $k): int {$v=filter_var($p[$k]??null,FILTER_VALIDATE_INT,['options'=>['min_range'=>1,'max_range'=>4294967295]]);if($v===false)fail(422,"Invalid $k");return $v;}
function choice(array $p,string $k,array $allowed): string {$v=strv($p,$k,50);if(!in_array($v,$allowed,true))fail(422,"Invalid $k");return $v;}
function datev(array $p,string $k): string {$v=strv($p,$k,10);$d=DateTimeImmutable::createFromFormat('!Y-m-d',$v);if(!$d||$d->format('Y-m-d')!==$v)fail(422,"Invalid $k (YYYY-MM-DD)");return $v;}
function timev(array $p,string $k): string {$v=strv($p,$k,8);if(!preg_match('/^(?:[01][0-9]|2[0-3]):[0-5][0-9](?::00)?$/D',$v))fail(422,"Invalid $k (HH:MM)");return substr($v,0,5).':00';}
function passwordv(array $p,string $key='password'): string {$v=$p[$key]??null;if(!is_string($v)||strlen($v)<8||strlen($v)>72||str_contains($v,"\0"))fail(422,'Password must contain 8–72 bytes');return $v;}
function usernamev(array $p): string {$v=strv($p,'username',50);if(!preg_match('/^[a-zA-Z0-9_.-]{3,50}$/D',$v))fail(422,'Username must be 3–50 letters, digits, dots, hyphens or underscores');return $v;}
function confirmed(array $p): void {if(($p['confirm']??false)!==true)fail(422,'Explicit confirmation required');}
function start_session(): void {ini_set('session.use_strict_mode','1');session_name('clinic_session');session_set_cookie_params(['lifetime'=>0,'path'=>'/clinic-management/','secure'=>cfg()['secure_cookie'],'httponly'=>true,'samesite'=>'Strict']);session_start();}
function clear_session(): void {$_SESSION=[];session_regenerate_id(true);}
function current_user(bool $allowChange=false): array {if(!isset($_SESSION['uid'],$_SESSION['last'],$_SESSION['version'])||time()-$_SESSION['last']>=900){clear_session();fail(401,'Login required or session expired');}$u=one('SELECT user_id,username,role,status,must_change_password,session_version FROM users WHERE user_id=?',[$_SESSION['uid']]);if(!$u||$u['status']!=='Active'||(int)$u['session_version']!==(int)$_SESSION['version']){clear_session();fail(401,'Session invalid');}$_SESSION['last']=time();if(!$allowChange&&(int)$u['must_change_password'])fail(403,'Change temporary password first');return $u;}
function role(array $u,string ...$allowed): void {if(!in_array($u['role'],$allowed,true))fail(403,'Access denied');}
function profile_id(array $u,string $table,string $key): int {$r=one("SELECT $key FROM $table WHERE user_id=?",[$u['user_id']]);if(!$r)fail(403,'Profile missing');return (int)$r[$key];}
function csrf(): void {if(!isset($_SESSION['csrf'])||!hash_equals($_SESSION['csrf'],$_SERVER['HTTP_X_CSRF_TOKEN']??''))fail(403,'CSRF token missing or invalid');}
function found(?array $r): array {if(!$r)fail(404,'Record not found');return $r;}
function reply(mixed $data,int $code=200): never {http_response_code($code);echo json_encode(['success'=>true,'data'=>$data],JSON_INVALID_UTF8_SUBSTITUTE|JSON_UNESCAPED_SLASHES);exit;}
function maintenance_lock(bool $exclusive=false){$h=fopen(cfg()['lock_file'],'c+');if(!$h||!flock($h,$exclusive?LOCK_EX:LOCK_SH))throw new RuntimeException('Cannot acquire maintenance lock');return $h;}
