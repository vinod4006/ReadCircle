# Terraform AWS S3 Static Website Deployment

## Prerequisites
- [Terraform](https://www.terraform.io/downloads.html) installed
- AWS CLI configured with credentials (`aws configure`)

## Usage

1. Initialize Terraform:
   ```sh
   terraform init
   ```
2. Plan the deployment:
   ```sh
   terraform plan
   ```
3. Apply the deployment:
   ```sh
   terraform apply
   ```
   - Note the output `bucket_name` and `website_url`.

4. Build your React app:
   ```sh
   npm run build
   ```
5. Upload the build output to S3:
   ```sh
   aws s3 sync build/ s3://<bucket_name> --delete
   ```
   - Replace `<bucket_name>` with the value from Terraform output.

6. Access your site at the `website_url` output.

---

**Note:** This setup is public-read for MVP/demo purposes. For production, use more restrictive policies.
