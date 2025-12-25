use strict;
use warnings; 

my $file = $ARGV[0];
print "File is $file";
unless(open FILE, '>'.$file) {
    die "\nUnable to create $file\n";
}
print FILE "some text";
print "file created";
close FILE;