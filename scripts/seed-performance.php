<?php
if(PHP_SAPI!=='cli'||($argv[1]??'')!=='--disposable-test-only')exit("Use only on disposable DB: php seed-performance.php --disposable-test-only\n");
require dirname(__DIR__).'/app/core.php';$lock=maintenance_lock(true);tx(function(){for($i=1;$i<=10000;$i++)run('INSERT INTO patients(full_name,birthdate,sex,contact_no,address) VALUES(?,?,?,?,?)',['Synthetic Test '.str_pad((string)$i,5,'0',STR_PAD_LEFT),'2000-01-01','Not specified','09000000000','Fictional test data']);audit(null,'seed_performance','patients');});echo "Inserted 10000 fictional patients.\n";
