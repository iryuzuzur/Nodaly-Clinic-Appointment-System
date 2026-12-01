<?php
if(PHP_SAPI!=='cli')exit(1);
require dirname(__DIR__).'/app/core.php';require dirname(__DIR__).'/app/backup.php';
try{$lock=maintenance_lock();if(is_file(dirname(cfg()['lock_file']).'/restore-in-progress'))throw new RuntimeException('Restore pending');echo json_encode(make_backup(null)).PHP_EOL;}catch(Throwable $e){fwrite(STDERR,'Backup failed: '.get_class($e).PHP_EOL);exit(1);}
