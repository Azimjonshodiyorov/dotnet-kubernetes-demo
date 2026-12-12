# CloudNativePG HA
Create a disposable kind cluster named enterprise-lab; install a pinned, compatible CNPG operator following https://cloudnative-pg.io/docs/ . Default StorageClass required.
```bash
kubectl --context kind-enterprise-lab create namespace enterprise-lab
kubectl --context kind-enterprise-lab apply -f labs/ha/cluster.yaml
kubectl --context kind-enterprise-lab -n enterprise-lab get cluster,pods,svc
```
In the local lab only: write a synthetic row, identify primary using operator status, delete that pod, observe failover, check row and replica health. Record RTO/RPO rather than assuming zero loss. Backup not configured here; configure object store with synthetic credentials before PITR drill. Patroni/pgBackRest are separate alternatives for an appropriate environment. Cleanup disposable cluster with kind delete cluster --name enterprise-lab after review.
