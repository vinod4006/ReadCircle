resource "aws_s3_bucket_public_access_block" "frontend" {
  bucket                  = aws_s3_bucket.frontend.id
  block_public_acls       = false
  block_public_policy     = false
  ignore_public_acls      = false
  restrict_public_buckets = false
}
# Terraform configuration for deploying React static site to AWS S3

provider "aws" {
  region = "us-east-1"
}

resource "aws_s3_bucket" "frontend" {
  bucket = "readcircle-frontend-mvp-${random_id.suffix.hex}"
  # acl removed; public access is managed by bucket policy

  website {
    index_document = "index.html"
    error_document = "index.html"
  }
}

resource "random_id" "suffix" {
  byte_length = 4
}

resource "aws_s3_bucket_policy" "public_read" {
  bucket = aws_s3_bucket.frontend.id
  policy = data.aws_iam_policy_document.public_read.json
}

data "aws_iam_policy_document" "public_read" {
  statement {
    actions   = ["s3:GetObject"]
    resources = ["${aws_s3_bucket.frontend.arn}/*"]
    principals {
      type        = "*"
      identifiers = ["*"]
    }
  }
}

output "bucket_name" {
  value = aws_s3_bucket.frontend.bucket
}

output "website_url" {
  value = aws_s3_bucket.frontend.website_endpoint
}
