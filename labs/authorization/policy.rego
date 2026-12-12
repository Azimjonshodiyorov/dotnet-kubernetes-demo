package enterprise.authz
import rego.v1

default allow := false

allow if {
  input.subject.tenant == input.resource.tenant
  input.action == "read"
  "schools.read" in input.subject.permissions
}
