package enterprise.authz
import rego.v1

test_same_tenant if {
  allow with input as {"subject":{"tenant":"a","permissions":["schools.read"]},"resource":{"tenant":"a"},"action":"read"}
}
test_cross_tenant_denied if {
  not allow with input as {"subject":{"tenant":"a","permissions":["schools.read"]},"resource":{"tenant":"b"},"action":"read"}
}
test_write_denied if {
  not allow with input as {"subject":{"tenant":"a","permissions":["schools.read"]},"resource":{"tenant":"a"},"action":"write"}
}
