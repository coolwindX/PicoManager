// Test-only ABI fixture. No USB access. Linked into the test output on Linux only.
#include <stdint.h>
#include <string.h>
#include <stddef.h>
static int mode, deletes, edits, reads, pins, remaining = 8;
static unsigned char key_id[42] = { 0, 0xfa, 0x20, 0, 0xf1, 0xd0, 2, 6 }, user_id[] = { 0, 1 };
static unsigned char model[] = {0x89,0xfb,0x94,0xb7,6,0xc9,0x36,0x73,0x9b,0x7e,0x30,0x52,0x6d,0x96,0x81,0x45};
static char *names[] = {"credMgmt", "clientPin", "alwaysUv"};
static unsigned char options[] = {1,1,0};

void fixture(int n) { mode = n; model[0] = n == 1 ? 0 : 0x89; options[1] = n != 5; }
int count(int n) { return n == 0 ? reads : n == 1 ? edits : n == 2 ? deletes : pins; }
#define OBJ(n) void *fido_##n##_new(void) {return model;} void fido_##n##_free(void **p) {*p = NULL;}
OBJ(dev)
OBJ(cred)
OBJ(cbor_info)
OBJ(credman_metadata)
OBJ(credman_rp)
OBJ(credman_rk)

void fido_init(int flags) {}
void *fido_dev_info_new(size_t n) {return model;}
void fido_dev_info_free(void **ptr, size_t n) {*ptr = NULL;}
int fido_dev_info_manifest(void *p, size_t n, size_t *r) {*r = 2; return 0;}
void *fido_dev_info_ptr(void *p, size_t i) {return model + i;}
short fido_dev_info_vendor(void *p) {return p == model ? 0x2e8a : 1;}
short fido_dev_info_product(void *p) {return 0x10fe;}
char *fido_dev_info_path(void *p) {return "test";}
int fido_dev_set_timeout(void *p, int t) {return t == 30000 ? 0 : 1;}
int fido_dev_open(void *p, char *path) {return strcmp(path, "test");}
int fido_dev_close(void *p) {return 0;}
int fido_dev_get_cbor_info(void *p, void *q) {return mode == 2 ? -2 : 0;}
unsigned char *fido_cbor_info_aaguid_ptr(void *p) {return model;}
size_t fido_cbor_info_aaguid_len(void *p) {return sizeof(model);}
char **fido_cbor_info_options_name_ptr(void *p) {return names;}
unsigned char *fido_cbor_info_options_value_ptr(void *p) {return options;}
size_t fido_cbor_info_options_len(void *p) {return 3;}
uint64_t fido_cbor_info_fwversion(void *p) {return 0x0804;}
uint64_t fido_cbor_info_minpinlen(void *p) {return 4;}
unsigned char fido_cbor_info_new_pin_required(void *p) {return mode == 6;}
int fido_dev_get_retry_count(void *p, int *n) {*n = mode == 8 ? 0 : remaining; return 0;}
int fido_dev_set_pin(void *p, char *next, char *prev) {
    if (strcmp(next,"12345") || (mode == 5 ? prev != NULL : (!prev || strcmp(prev,"1234")))) return 1;
    ++pins; return 0;
}
int fido_credman_get_dev_metadata(void *p, void *q, char *pin) {
    ++reads;
    if (strcmp(pin,"1234")) {remaining--; return 0x31;} remaining = 8; return 0;
}
uint64_t fido_credman_rk_existing(void *p) {return mode == 3 || mode == 7 ? 0 : mode == 4 ? 2 : 1;}
uint64_t fido_credman_rk_remaining(void *p) {return mode == 3 || mode == 7 ? 256 : 99;}
int fido_credman_get_dev_rp(void *p, void *q, char *pin) {return mode == 3 ? 0x2e : strcmp(pin,"1234");}
size_t fido_credman_rp_count(void *p) {return 1;}
char *fido_credman_rp_id(void *p, size_t i) {return "example.org";}
int fido_credman_get_dev_rk(void *p, char *site, void *q, char *pin) {return strcmp(site,"example.org") || strcmp(pin,"1234");}
size_t fido_credman_rk_count(void *p) {return mode == 7 ? 256 : 1;}
void *fido_credman_rk(void *p, size_t i) {key_id[41] = (unsigned char)i; return model;}
char *fido_cred_user_name(void *p) {return "user";}
char *fido_cred_display_name(void *p) {return "测试";}
unsigned char *fido_cred_id_ptr(void *p) {return key_id;}
size_t fido_cred_id_len(void *p) {return sizeof(key_id);}
unsigned char *fido_cred_user_id_ptr(void *p) {return user_id;}
size_t fido_cred_user_id_len(void *p) {return sizeof(user_id);}
int fido_cred_set_id(void *p, unsigned char *id, size_t n) {return n != sizeof(key_id) || memcmp(id,key_id,n);}
int fido_cred_set_user(void *p, unsigned char *id, size_t n, char *name, char *display, void *icon) {
    return n != sizeof(user_id) || memcmp(id,user_id,n) || strcmp(name,"edited") || strcmp(display,"新名称") || icon;
}
int fido_credman_set_dev_rk(void *p, void *q, char *pin) {++edits; return strcmp(pin,"1234");}
int fido_credman_del_dev_rk(void *p, unsigned char *id, size_t n, char *pin) {
    ++deletes;
    return n != sizeof(key_id) || memcmp(id,key_id,n) || strcmp(pin,"1234");
}
